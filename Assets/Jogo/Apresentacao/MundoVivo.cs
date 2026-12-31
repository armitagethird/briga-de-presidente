using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jogo.Mapa;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Jogo.Apresentacao
{
    /// <summary>
    /// O que acontece sozinho no mapa: navios, gaivotas, nuvens, o vulcão e, um de cada vez, a baleia, a tempestade, o submarino e as visitas do céu. É só enfeite deste
    /// computador: não sabe das regras, não aceita clique e sai da frente quando os dados caem na água.
    /// </summary>
    public sealed class MundoVivo : MonoBehaviour
    {
        [Serializable]
        public sealed class Recursos
        {
            public Mesh Navio, Baleia, Submarino, Cratera, Raio, Gaivotas, Quadro;
            public Material Casco, Chumbo, Rocha, Faisca, Pena;
            /// <summary>Para os modelos que já trazem a cor de cada parte.</summary>
            public Material Colorido;
            public Material Rastro, Nuvem, Sombra, Tempestade, Fumaca, Esguicho;
        }

        sealed class Navio
        {
            public Volta Volta;
            public float Andado, Tamanho, Presenca = 1f;
            public Transform Corpo, Rastro;
            public Material Espuma;
        }

        sealed class Nuvem
        {
            public Vector2 Lugar;
            public Transform Fiapo, Sombra;
            public Material Vapor, Escuro;
        }

        const string PaisDoVulcao = "islandia";
        const float VelocidadeDoNavio = 0.11f, VelocidadeDasGaivotas = 0.38f, VelocidadeDaBaleia = 0.09f;
        const float AlturaDasGaivotas = 0.5f, AlturaDaNuvem = 1.4f, AlturaDaTempestade = 0.75f;
        /// <summary>Logo acima do país que mais sobe com o balanço.</summary>
        const float AlturaDaSombra = 0.14f + Balanco.Maximo;
        const float DuracaoDaBaleia = 10f, DuracaoDaTempestade = 17f, DuracaoDoSubmarino = 13f, VelocidadeDoSubmarino = 0.07f;
        const float IntervaloMinimo = 4f, IntervaloMaximo = 9f;
        /// <summary>Quanto do mundo além do mapa as nuvens atravessam antes de dar a volta.</summary>
        const float SobraDasNuvens = 3f;
        /// <summary>O quanto um navio e a baleia, ou o submarino, podem andar um na direção do outro enquanto estão na tona, com folga.</summary>
        const float LongeDosNavios = 2.5f;
        static readonly Vector2 Vento = new(0.22f, 0.04f);
        static readonly Vector2[] TamanhosDasNuvens = { new(4.6f, 2.2f), new(3.4f, 1.7f), new(5.2f, 1.9f) };
        static readonly Vector2 TamanhoDaTempestade = new(1.7f, 1.15f);
        static readonly int Cor = Shader.PropertyToID("_Cor"), Presenca = Shader.PropertyToID("_Presenca"), Clarao = Shader.PropertyToID("_Clarao"), Frente = Shader.PropertyToID("_Frente");
        static readonly int Semente = Shader.PropertyToID("_Semente"), Altura = Shader.PropertyToID("_Altura"), Numeros = Shader.PropertyToID("_Numeros"), Area = Shader.PropertyToID("_Area");

        [SerializeField] float nivelDoMar;
        [SerializeField] Recursos recursos;
        [SerializeField] CeuVivo ceu;

        readonly List<Material> copias = new();
        /// <summary>Os países com a tropa em terra. A que fica no mar não sobe, senão descolaria da ponte dela.</summary>
        TerritorioVisual[] emTerra;
        Navio[] navios;
        Nuvem[] nuvens;
        Volta voo;
        Vector2[] altoMar;
        Rect area;
        Curvatura curvatura;
        Texture2D numeros;
        /// <summary>Deita um quadro de frente para a câmera, com uv.y para cima na tela. A câmera nunca gira.</summary>
        Quaternion paraACamera;
        Vector2 vulcao;
        Transform bando, cratera, submarino, esteiraDoSubmarino, baleia, esteira, esguicho, tempestade, raio, sombraDaTempestade;
        Material fumaca, espumaDoSubmarino, espumaDaBaleia, jato, trovoada, escuroDaTempestade;
        Light clarao;
        Rect? ocupada;
        float voado, presencaDoBando = 1f, presencaDasNuvens = 1f, presencaDaFumaca = 1f;

        public void Configurar(float nivelDoMar, Recursos recursos, CeuVivo ceu) => (this.nivelDoMar, this.recursos, this.ceu) = (nivelDoMar, recursos, ceu);

        /// <summary>Os dados vão cair nesta área: o que estiver nela some, e as nuvens se abrem no mapa todo.</summary>
        public void Afastar(Rect area)
        {
            ocupada = area;
            ceu.Liberar(false);
        }

        public void Voltar()
        {
            ocupada = null;
            ceu.Liberar(true);
        }

        void Awake() => enabled = false;

        public void Abrir(DefinicaoDeMapa mapa, TerritorioVisual[] territorios)
        {
            emTerra = Array.FindAll(territorios, t => !mapa.TemPorto(mapa.Territorio(t.Id)));
            (area, curvatura) = (mapa.Area, mapa.Curvatura);
            numeros = MascaraDosNumeros.Gerar(mapa);
            paraACamera = Camera.main.transform.rotation * Quaternion.Euler(-90f, 0f, 0f);
            var agua = new AguaNavegavel(mapa);
            altoMar = agua.AltoMar(1.3f);
            navios = agua.Navios().Select(CriarNavio).ToArray();
            nuvens = TamanhosDasNuvens.Select(CriarNuvem).ToArray();
            voo = agua.Gaivotas();
            bando = Criar("Gaivotas", recursos.Gaivotas, recursos.Pena, transform);
            CriarVulcao(mapa, Array.Find(territorios, t => t.Id == PaisDoVulcao).transform);
            CriarBaleia();
            CriarTempestade();
            espumaDoSubmarino = Copiar(recursos.Rastro);
            submarino = Criar("Submarino", recursos.Submarino, recursos.Chumbo, transform);
            esteiraDoSubmarino = Criar("Esteira do submarino", recursos.Quadro, espumaDoSubmarino, transform);
            esteiraDoSubmarino.localScale = new Vector3(0.42f, 1f, 1.05f);
            foreach (var parte in new[] { submarino, esteiraDoSubmarino }) parte.gameObject.SetActive(false);
            ceu.Abrir(mapa);
            enabled = true;
            StartCoroutine(Acontecer());
        }

        void OnDestroy()
        {
            foreach (var copia in copias) Destroy(copia);
            Destroy(numeros);
            default(Balanco).MandarAosShaders();
        }

        void Update()
        {
            var balanco = new Balanco(Time.time);
            balanco.MandarAosShaders();
            foreach (var territorio in emTerra) territorio.Balancar(balanco);
            foreach (var navio in navios) Navegar(navio);
            Voar();
            presencaDasNuvens = Mudar(presencaDasNuvens, ocupada == null, 1.5f);
            foreach (var nuvem in nuvens) Soprar(nuvem);
            cratera.localPosition = curvatura.Apoiar(vulcao, ParametrosDaPeca.Padrao.Altura + balanco.Altura(vulcao)).position;
            presencaDaFumaca = Mudar(presencaDaFumaca, Livre(vulcao, 0.8f), 1.5f);
            fumaca.SetFloat(Presenca, presencaDaFumaca);
        }

        void Navegar(Navio navio)
        {
            navio.Andado += VelocidadeDoNavio * Time.deltaTime;
            var lugar = navio.Volta.Em(navio.Andado);
            var rumo = navio.Volta.Em(navio.Andado + 0.35f) - navio.Volta.Em(navio.Andado - 0.35f);
            navio.Presenca = Mudar(navio.Presenca, Livre(lugar, 0.5f), 2.5f);
            var pose = Apontado(lugar, rumo, nivelDoMar + 0.02f);
            var jogo = Quaternion.Euler(2.5f * Mathf.Sin(Time.time * 1.3f + navio.Tamanho * 40f), 0f, 4f * Mathf.Sin(Time.time * 0.9f + navio.Tamanho * 70f));
            navio.Corpo.SetPositionAndRotation(pose.position, pose.rotation * jogo);
            navio.Corpo.localScale = Vector3.one * (navio.Tamanho * navio.Presenca);
            // A proa do rastro acompanha a do navio, que fica a 0.21 do centro.
            navio.Rastro.SetPositionAndRotation(pose.position + pose.rotation * Vector3.forward * ((0.21f - 0.6f) * navio.Tamanho), pose.rotation);
            navio.Espuma.SetFloat(Presenca, navio.Presenca);
        }

        void Voar()
        {
            voado += VelocidadeDasGaivotas * Time.deltaTime;
            var lugar = voo.Em(voado);
            presencaDoBando = Mudar(presencaDoBando, Livre(lugar, 0.9f), 1.5f);
            // Em vez de sumir no lugar, o bando ganha altura.
            var pose = Apontado(lugar, voo.Em(voado + 0.4f) - voo.Em(voado - 0.4f), AlturaDasGaivotas + 1.5f * (1f - presencaDoBando));
            bando.SetPositionAndRotation(pose.position, pose.rotation);
            bando.localScale = Vector3.one * presencaDoBando;
        }

        void Soprar(Nuvem nuvem)
        {
            nuvem.Lugar += Vento * Time.deltaTime;
            if (nuvem.Lugar.x > area.xMax + SobraDasNuvens) nuvem.Lugar = new Vector2(area.xMin - SobraDasNuvens, Random.Range(area.yMin, area.yMax));
            var beirada = Mathf.Min(nuvem.Lugar.x - area.xMin, area.xMax - nuvem.Lugar.x) + SobraDasNuvens;
            var presenca = presencaDasNuvens * Mathf.Clamp01(beirada / 2f);
            // De perto, na batalha, uma nuvem invisível ainda custaria a tela inteira de ruído.
            nuvem.Fiapo.gameObject.SetActive(presenca > 0f);
            nuvem.Sombra.gameObject.SetActive(presenca > 0f);
            Pousar(nuvem.Fiapo, nuvem.Lugar, AlturaDaNuvem);
            Pousar(nuvem.Sombra, SombraDe(nuvem.Lugar, AlturaDaNuvem), AlturaDaSombra);
            nuvem.Vapor.SetFloat(Presenca, presenca);
            nuvem.Escuro.SetFloat(Presenca, presenca);
        }

        /// <summary>Uma surpresa de cada vez, com calmaria entre elas.</summary>
        IEnumerator Acontecer()
        {
            // O lugar é sorteado só na hora: até lá os navios mudaram de lugar.
            var surpresas = new Func<IEnumerator>[]
            {
                ceu.Espionar, () => NoMar(Respirar), () => NoMar(ceu.Abastecer), () => NoMar(Emergir), ceu.Espionar, () => NoMar(Trovejar),
            };
            for (var i = 0; ; i++)
            {
                yield return new WaitForSeconds(Random.Range(IntervaloMinimo, IntervaloMaximo));
                if (ocupada == null) yield return surpresas[i % surpresas.Length]();
            }

            IEnumerator NoMar(Func<Vector2, IEnumerator> surpresa)
            {
                if (Sortear() is { } lugar) yield return surpresa(lugar);
            }
        }

        /// <summary>A baleia sobe, espirra duas vezes e mergulha de cabeça, com a cauda para fora.</summary>
        IEnumerator Respirar(Vector2 lugar)
        {
            var angulo = Random.Range(0f, 2f * Mathf.PI);
            var rumo = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));
            var presenca = 1f;
            Ligar(true);
            for (var tempo = 0f; tempo < DuracaoDaBaleia && presenca > 0f; tempo += Time.deltaTime)
            {
                lugar += rumo * (VelocidadeDaBaleia * Time.deltaTime);
                presenca = Mudar(presenca, Livre(lugar, 0.8f), 2f);
                var fora = Mathf.SmoothStep(0f, 1f, tempo / 1.8f);
                var mergulho = Mathf.Clamp01((tempo - 7.4f) / 2.4f);
                var fundo = Mathf.Lerp(-0.2f, -0.02f, fora) - 0.42f * mergulho * mergulho * mergulho - 0.3f * (1f - presenca);
                var pose = Apontado(lugar, rumo, nivelDoMar + fundo);
                var inclinacao = Mathf.Lerp(-10f, 3f * Mathf.Sin(tempo * 1.4f), fora) + 62f * Mathf.SmoothStep(0f, 1f, mergulho * 1.6f);
                baleia.SetPositionAndRotation(pose.position, pose.rotation * Quaternion.Euler(inclinacao, 0f, 0f));

                var tona = Apontado(lugar, rumo, nivelDoMar + 0.02f);
                esteira.SetPositionAndRotation(tona.position + tona.rotation * Vector3.forward * -0.25f, tona.rotation);
                espumaDaBaleia.SetFloat(Presenca, 0.7f * fora * (1f - mergulho) * presenca);

                var sopro = tempo - (tempo < 4.8f ? 2.2f : 4.8f);
                esguicho.position = tona.position + tona.rotation * new Vector3(0f, 0.06f, 0.2f) + esguicho.forward * (esguicho.localScale.z / 2f);
                jato.SetFloat(Frente, Mathf.Clamp01(sopro / 0.45f));
                jato.SetFloat(Presenca, sopro < 0f ? 0f : Mathf.Clamp01(1f - sopro / 1.5f) * presenca);
                yield return null;
            }
            Ligar(false);

            void Ligar(bool ligada)
            {
                baleia.gameObject.SetActive(ligada);
                esteira.gameObject.SetActive(ligada);
                esguicho.gameObject.SetActive(ligada);
            }
        }

        /// <summary>O submarino sobe, navega um pouco na tona e mergulha de novo.</summary>
        IEnumerator Emergir(Vector2 lugar)
        {
            var angulo = Random.Range(0f, 2f * Mathf.PI);
            var rumo = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));
            var presenca = 1f;
            submarino.gameObject.SetActive(true);
            esteiraDoSubmarino.gameObject.SetActive(true);
            for (var tempo = 0f; tempo < DuracaoDoSubmarino && presenca > 0f; tempo += Time.deltaTime)
            {
                lugar += rumo * (VelocidadeDoSubmarino * Time.deltaTime);
                presenca = Mudar(presenca, Livre(lugar, 0.6f), 2f);
                // Primeiro só o periscópio, depois o casco.
                var fora = Mathf.SmoothStep(0f, 1f, Mathf.Min(tempo - 1.5f, DuracaoDoSubmarino - tempo) / 2.5f) * presenca;
                var espiada = Mathf.Clamp01(Mathf.Min(tempo, DuracaoDoSubmarino - tempo) / 0.8f);
                var pose = Apontado(lugar, rumo, nivelDoMar - 0.26f + 0.07f * espiada + 0.19f * fora);
                var bico = 7f * (tempo < DuracaoDoSubmarino / 2f ? -1f : 1f) * fora * (1f - fora) * 4f;
                submarino.SetPositionAndRotation(pose.position, pose.rotation * Quaternion.Euler(bico, 0f, 0f));
                var tona = Apontado(lugar, rumo, nivelDoMar + 0.02f);
                esteiraDoSubmarino.SetPositionAndRotation(tona.position + tona.rotation * Vector3.forward * -0.22f, tona.rotation);
                espumaDoSubmarino.SetFloat(Presenca, 0.25f * espiada + 0.75f * fora);
                yield return null;
            }
            submarino.gameObject.SetActive(false);
            esteiraDoSubmarino.gameObject.SetActive(false);
        }

        IEnumerator Trovejar(Vector2 lugar)
        {
            float presenca = 1f, forca = 0f, proximo = 4f;
            Ligar(true);
            for (var tempo = 0f; tempo < DuracaoDaTempestade && presenca > 0f; tempo += Time.deltaTime)
            {
                // Bem mais devagar que as nuvens: em 17 s não pode sair do alto-mar e pôr um raio em cima de uma tropa.
                lugar += Vento * (0.15f * Time.deltaTime);
                presenca = Mudar(presenca, Livre(lugar, 1.4f), 2f);
                var corpo = Mathf.Clamp01(Mathf.Min(tempo, DuracaoDaTempestade - tempo) / 3.5f) * presenca;
                Pousar(tempestade, lugar, AlturaDaTempestade);
                Pousar(sombraDaTempestade, SombraDe(lugar, AlturaDaTempestade), AlturaDaSombra);
                trovoada.SetFloat(Presenca, corpo);
                escuroDaTempestade.SetFloat(Presenca, corpo);

                forca = Mathf.Max(0f, forca - Time.deltaTime * 3.5f);
                if (tempo > proximo && corpo == 1f)
                {
                    (forca, proximo) = (1f, tempo + Random.Range(2.2f, 4f));
                    var queda = lugar + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.1f));
                    raio.position = curvatura.Apoiar(queda, nivelDoMar).position;
                    raio.localScale = new Vector3(Random.value < 0.5f ? -0.6f : 0.6f, AlturaDaTempestade, 0.6f);
                    clarao.transform.position = raio.position + Vector3.up * 0.35f;
                }
                raio.gameObject.SetActive(forca > 0.45f);
                clarao.enabled = forca > 0f;
                clarao.intensity = 5f * forca;
                trovoada.SetFloat(Clarao, 0.6f * forca * corpo);
                yield return null;
            }
            Ligar(false);

            void Ligar(bool ligada)
            {
                tempestade.gameObject.SetActive(ligada);
                sombraDaTempestade.gameObject.SetActive(ligada);
                raio.gameObject.SetActive(false);
                clarao.enabled = false;
            }
        }

        Navio CriarNavio(Volta volta, int i)
        {
            var navio = new Navio { Volta = volta, Andado = volta.Comprimento * 0.37f * i, Tamanho = 1f - 0.13f * i, Espuma = Copiar(recursos.Rastro) };
            navio.Corpo = Criar("Navio", recursos.Navio, recursos.Casco, transform);
            navio.Rastro = Criar("Rastro", recursos.Quadro, navio.Espuma, transform);
            navio.Rastro.localScale = new Vector3(0.5f, 1f, 1.2f) * navio.Tamanho;
            return navio;
        }

        Nuvem CriarNuvem(Vector2 tamanho, int i)
        {
            var nuvem = new Nuvem { Vapor = Copiar(recursos.Nuvem), Escuro = Copiar(recursos.Sombra) };
            nuvem.Lugar = new Vector2(Mathf.Lerp(area.xMin, area.xMax, (i + 0.5f) / TamanhosDasNuvens.Length), Mathf.Lerp(area.yMin, area.yMax, (0.35f + i * 0.4f) % 1f));
            nuvem.Fiapo = Estender("Nuvem", nuvem.Vapor, tamanho, AlturaDaNuvem);
            nuvem.Sombra = Estender("Sombra da nuvem", nuvem.Escuro, tamanho, 0f);
            // A sombra tem de ter o mesmo desenho da nuvem.
            var semente = new Vector4(i * 17.3f, i * 9.1f);
            nuvem.Vapor.SetVector(Semente, semente);
            nuvem.Escuro.SetVector(Semente, semente);
            return nuvem;
        }

        void CriarVulcao(DefinicaoDeMapa mapa, Transform pais)
        {
            var costa = mapa.Contornos(mapa.Territorio(PaisDoVulcao))[0];
            vulcao = costa.Aggregate(Vector2.zero, (soma, ponto) => soma + ponto) / costa.Count;
            cratera = Criar("Vulcão", recursos.Cratera, recursos.Rocha, pais);
            fumaca = Copiar(recursos.Fumaca);
            var coluna = Criar("Fumaça", recursos.Quadro, fumaca, cratera);
            coluna.rotation = paraACamera;
            coluna.localScale = new Vector3(0.55f, 1f, 0.85f);
            coluna.localPosition = Vector3.up * 0.08f + coluna.forward * (coluna.localScale.z / 2f);
        }

        void CriarBaleia()
        {
            (espumaDaBaleia, jato) = (Copiar(recursos.Rastro), Copiar(recursos.Esguicho));
            baleia = Criar("Baleia", recursos.Baleia, recursos.Colorido, transform);
            esteira = Criar("Esteira da baleia", recursos.Quadro, espumaDaBaleia, transform);
            esteira.localScale = new Vector3(0.75f, 1f, 1.15f);
            esguicho = Criar("Esguicho", recursos.Quadro, jato, transform);
            esguicho.rotation = paraACamera;
            esguicho.localScale = new Vector3(0.3f, 1f, 0.42f);
            foreach (var parte in new[] { baleia, esteira, esguicho }) parte.gameObject.SetActive(false);
        }

        void CriarTempestade()
        {
            (trovoada, escuroDaTempestade) = (Copiar(recursos.Tempestade), Copiar(recursos.Tempestade));
            escuroDaTempestade.SetColor(Cor, recursos.Sombra.GetColor(Cor));
            tempestade = Estender("Tempestade", trovoada, TamanhoDaTempestade, AlturaDaTempestade);
            sombraDaTempestade = Estender("Sombra da tempestade", escuroDaTempestade, TamanhoDaTempestade, 0f);
            raio = Criar("Raio", recursos.Raio, recursos.Faisca, transform);
            raio.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            clarao = new GameObject("Clarão").AddComponent<Light>();
            clarao.transform.SetParent(transform, false);
            (clarao.type, clarao.range, clarao.color, clarao.enabled) = (LightType.Point, 2.6f, new Color(0.65f, 0.82f, 1f), false);
            foreach (var parte in new[] { tempestade, sombraDaTempestade, raio }) parte.gameObject.SetActive(false);
        }

        internal static Transform Criar(string nome, Mesh malha, Material material, Transform pai)
        {
            var objeto = new GameObject(nome);
            objeto.transform.SetParent(pai, false);
            objeto.AddComponent<MeshFilter>().sharedMesh = malha;
            objeto.AddComponent<MeshRenderer>().sharedMaterial = material;
            return objeto.transform;
        }

        Transform Estender(string nome, Material material, Vector2 tamanho, float altura)
        {
            var quadro = Criar(nome, recursos.Quadro, material, transform);
            quadro.localScale = new Vector3(tamanho.x, 1f, tamanho.y);
            material.SetFloat(Altura, altura);
            // A sombra fica embaixo das peças e não precisa se abrir para os números.
            if (altura == 0f) return quadro;
            material.SetTexture(Numeros, numeros);
            material.SetVector(Area, new Vector4(area.xMin, area.yMin, area.width, area.height));
            return quadro;
        }

        /// <summary>Cada coisa muda o próprio material durante o jogo, então o arquivo dele fica como o montador deixou.</summary>
        Material Copiar(Material original)
        {
            var copia = new Material(original);
            copias.Add(copia);
            return copia;
        }

        void Pousar(Transform coisa, Vector2 lugar, float altura)
        {
            var pose = curvatura.Apoiar(lugar, altura);
            coisa.SetPositionAndRotation(pose.position, pose.rotation);
        }

        Pose Apontado(Vector2 lugar, Vector2 rumo, float altura)
        {
            var pose = curvatura.Apoiar(lugar, altura);
            return new Pose(pose.position, pose.rotation * Quaternion.LookRotation(new Vector3(rumo.x, 0f, rumo.y)));
        }

        /// <summary>Onde o sol joga a sombra de algo que está nesta altura.</summary>
        static Vector2 SombraDe(Vector2 lugar, float altura)
        {
            var luz = RenderSettings.sun.transform.forward;
            return lugar + new Vector2(luz.x, luz.z) * (altura / -luz.y);
        }

        /// <summary>Um ponto do alto-mar longe dos navios, ou nada se o sorteio não achar logo.</summary>
        Vector2? Sortear()
        {
            for (var tentativa = 0; tentativa < 30; tentativa++)
            {
                var lugar = altoMar[Random.Range(0, altoMar.Length)];
                if (navios.All(n => Vector2.Distance(n.Volta.Em(n.Andado), lugar) > LongeDosNavios)) return lugar;
            }
            return null;
        }

        bool Livre(Vector2 lugar, float espaco) =>
            ocupada is not { } dados || !new Rect(dados.min - Vector2.one * espaco, dados.size + Vector2.one * (espaco * 2f)).Contains(lugar);

        static float Mudar(float presenca, bool presente, float rapidez) => Mathf.MoveTowards(presenca, presente ? 1f : 0f, rapidez * Time.deltaTime);
    }
}
