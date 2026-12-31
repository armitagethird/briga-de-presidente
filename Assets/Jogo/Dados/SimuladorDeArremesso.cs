using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jogo.Dados
{
    /// <summary>
    /// Joga os dados numa cena de física à parte e grava o movimento. Só aceita arremessos em que todos param planos, no chão e separados.
    /// </summary>
    public static class SimuladorDeArremesso
    {
        const int MaximoDeQuadros = 270;
        const int QuadrosParado = 8;
        const float Gravidade = 38f;
        const float BatidaMinima = 1.2f;
        /// <summary>Peça do mapa em lados de dado. É redonda em cima, para nenhum dado parar equilibrado nela.</summary>
        const float RaioDaPeca = 0.72f, AlturaDaPeca = 1.5f;
        /// <summary>O primeiro arremesso é exatamente o da mão. Cada nova tentativa treme um pouco mais.</summary>
        const float TremorPorTentativa = 0.5f, TremorMaximo = 4f;

        static int cenasCriadas;

        public static Arremesso Simular(PedidoDeArremesso pedido, int tentativas = 20)
        {
            // A física roda com dados de lado 1, para as tolerâncias do motor valerem em qualquer tamanho de mapa.
            var cena = SceneManager.CreateScene($"Arremesso {cenasCriadas++}", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            Vector2 tamanho = pedido.Area.size / pedido.Lado, meio = pedido.Area.center / pedido.Lado;
            var material = new PhysicsMaterial { bounciness = 0.36f, dynamicFriction = 0.42f, staticFriction = 0.46f, bounceCombine = PhysicsMaterialCombine.Maximum };
            Parede(cena, material, new Vector3(meio.x, -1f, meio.y), new Vector3(tamanho.x + 4f, 2f, tamanho.y + 4f));
            foreach (var lado in new[] { -1f, 1f })
            {
                Parede(cena, material, new Vector3(meio.x + lado * (tamanho.x / 2f + 1f), 15f, meio.y), new Vector3(2f, 34f, tamanho.y + 4f));
                Parede(cena, material, new Vector3(meio.x, 15f, meio.y + lado * (tamanho.y / 2f + 1f)), new Vector3(tamanho.x + 4f, 34f, 2f));
            }
            foreach (var tapado in pedido.Tapados)
                Parede(cena, material, new Vector3(tapado.center.x / pedido.Lado, 15f, tapado.center.y / pedido.Lado), new Vector3(tapado.width / pedido.Lado, 34f, tapado.height / pedido.Lado));
            foreach (var peca in pedido.Pecas) Peca(cena, material, peca / pedido.Lado);
            var corpos = pedido.Dados.Select(_ => Dado(cena, material)).ToArray();

            Arremesso arremesso = null;
            for (var tentativa = 1; tentativa <= tentativas && arremesso == null; tentativa++)
            {
                var (quadros, batidas) = Tentar(cena, corpos, pedido, tentativa);
                if (Acomodados(quadros[^1])) arremesso = Gravar(quadros, batidas, pedido, tentativa, false);
            }
            if (arremesso == null)
            {
                var (quadros, batidas) = Tentar(cena, corpos, pedido, 1);
                Conduzir(quadros, tamanho);
                arremesso = Gravar(quadros, batidas, pedido, tentativas + 1, true);
            }
            foreach (var objeto in cena.GetRootGameObjects()) objeto.SetActive(false);
            SceneManager.UnloadSceneAsync(cena);
            Object.Destroy(material);
            return arremesso;
        }

        static (List<Pose[]>, List<Batida>) Tentar(Scene cena, Rigidbody[] corpos, PedidoDeArremesso pedido, int tentativa)
        {
            var sorte = new System.Random(pedido.Semente * 31 + tentativa);
            var tremor = Mathf.Min((tentativa - 1) * TremorPorTentativa, TremorMaximo);
            for (var i = 0; i < corpos.Length; i++)
            {
                var (corpo, largada) = (corpos[i], pedido.Dados[i]);
                corpo.position = largada.Lugar.position / pedido.Lado;
                corpo.rotation = largada.Lugar.rotation;
                corpo.linearVelocity = largada.Velocidade / pedido.Lado + Tremer(1f);
                corpo.angularVelocity = largada.Giro + Tremer(3f);
            }

            var fisica = cena.GetPhysicsScene();
            var quadros = new List<Pose[]> { Poses(corpos) };
            var batidas = new List<Batida>();
            var velocidades = corpos.Select(c => c.linearVelocity).ToArray();
            for (int quadro = 1, parado = 0; quadro < MaximoDeQuadros && parado < QuadrosParado; quadro++)
            {
                foreach (var corpo in corpos) corpo.AddForce(Vector3.down * Gravidade, ForceMode.Acceleration);
                fisica.Simulate(Arremesso.Passo);
                quadros.Add(Poses(corpos));
                var quietos = true;
                for (var i = 0; i < corpos.Length; i++)
                {
                    var velocidade = corpos[i].linearVelocity;
                    var tranco = (velocidade - velocidades[i] - Vector3.down * (Gravidade * Arremesso.Passo)).magnitude;
                    if (tranco > BatidaMinima) batidas.Add(new Batida(quadro * Arremesso.Passo, tranco));
                    velocidades[i] = velocidade;
                    quietos &= velocidade.sqrMagnitude < 0.02f && corpos[i].angularVelocity.sqrMagnitude < 0.02f;
                }
                parado = quietos ? parado + 1 : 0;
            }
            return (quadros, batidas);

            Vector3 Tremer(float vezes) => new Vector3(Entre(), Entre(), Entre()) * (tremor * vezes);

            float Entre() => (float)sorte.NextDouble() * 2f - 1f;
        }

        static bool Acomodados(Pose[] fim)
        {
            for (var i = 0; i < fim.Length; i++)
            {
                if ((fim[i].rotation * OrientacaoDoDado.Normal(OrientacaoDoDado.FaceParaCima(fim[i].rotation))).y < 0.9995f) return false;
                if (Mathf.Abs(fim[i].position.y - 0.5f) > 0.03f) return false;
                for (var j = 0; j < i; j++)
                    if (Vector3.Distance(fim[i].position, fim[j].position) < 1.02f) return false;
            }
            return true;
        }

        /// <summary>Plano B: leva os dados, em um terço de segundo, para uma fileira no chão.</summary>
        static void Conduzir(List<Pose[]> quadros, Vector2 tamanho)
        {
            const int passos = 20;
            var inicio = quadros[^1];
            var espaco = Mathf.Min(1.3f, tamanho.x / inicio.Length);
            var fim = inicio.Select((pose, i) => new Pose(
                new Vector3((i - (inicio.Length - 1) / 2f) * espaco, 0.5f, 0f),
                Quaternion.FromToRotation(pose.rotation * OrientacaoDoDado.Normal(OrientacaoDoDado.FaceParaCima(pose.rotation)), Vector3.up) * pose.rotation)).ToArray();
            for (var passo = 1; passo <= passos; passo++)
            {
                var t = Mathf.SmoothStep(0f, 1f, passo / (float)passos);
                quadros.Add(inicio.Select((pose, i) => new Pose(Vector3.Lerp(pose.position, fim[i].position, t), Quaternion.Slerp(pose.rotation, fim[i].rotation, t))).ToArray());
            }
        }

        static Arremesso Gravar(List<Pose[]> quadros, List<Batida> batidas, PedidoDeArremesso pedido, int tentativas, bool arrumado)
        {
            var faces = quadros[^1].Select(pose => OrientacaoDoDado.FaceParaCima(pose.rotation)).ToArray();
            var noMapa = quadros.Select(quadro => quadro.Select(pose => new Pose(pose.position * pedido.Lado, pose.rotation)).ToArray()).ToList();
            return new Arremesso(noMapa, batidas, faces, tentativas, arrumado);
        }

        static Pose[] Poses(Rigidbody[] corpos) => corpos.Select(c => new Pose(c.position, c.rotation)).ToArray();

        static Rigidbody Dado(Scene cena, PhysicsMaterial material)
        {
            var corpo = Bloco(cena, "Dado", material, Vector3.one).AddComponent<Rigidbody>();
            corpo.useGravity = false;
            corpo.maxAngularVelocity = 40f;
            corpo.collisionDetectionMode = CollisionDetectionMode.Continuous;
            corpo.solverIterations = 12;
            return corpo;
        }

        static void Parede(Scene cena, PhysicsMaterial material, Vector3 centro, Vector3 tamanho) =>
            Bloco(cena, "Parede", material, tamanho).transform.position = centro;

        static void Peca(Scene cena, PhysicsMaterial material, Vector2 lugar)
        {
            var peca = new GameObject("Peça");
            SceneManager.MoveGameObjectToScene(peca, cena);
            var capsula = peca.AddComponent<CapsuleCollider>();
            (capsula.radius, capsula.height, capsula.sharedMaterial) = (RaioDaPeca, AlturaDaPeca * 2f, material);
            peca.transform.position = new Vector3(lugar.x, 0f, lugar.y);
        }

        static GameObject Bloco(Scene cena, string nome, PhysicsMaterial material, Vector3 tamanho)
        {
            var bloco = new GameObject(nome);
            SceneManager.MoveGameObjectToScene(bloco, cena);
            var caixa = bloco.AddComponent<BoxCollider>();
            caixa.size = tamanho;
            caixa.sharedMaterial = material;
            return bloco;
        }
    }
}
