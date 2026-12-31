using System;
using System.Linq;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    /// <summary>A partida vista pela rede: jogadas que chegam de fora e o que cada um pode saber.</summary>
    public sealed class TestesDasJogadas
    {
        static Regulamento Regras => Pessoa.Regras;

        sealed class AoAcaso : ISorteio
        {
            readonly System.Random sorte;
            public AoAcaso(System.Random sorte) => this.sorte = sorte;
            public int Dado() => sorte.Next(1, 7);
        }

        static T PelaRede<T>(T valor) => JsonUtility.FromJson<T>(JsonUtility.ToJson(valor));

        static void CadaPasso(int semente, int passos, Action<Partida, Lance> conferir)
        {
            var sorte = new System.Random(semente);
            var partida = Partida.Comecar(Regras, new[] { 0, 2, 3, 5 }, sorte.Next);
            for (var i = 0; i < passos && partida.Vencedor == null; i++) conferir(partida, partida.Jogar(Pessoa.Robo(partida, sorte), new AoAcaso(sorte)));
        }

        [Test]
        public void AVisaoDeCadaUmAcompanhaAPartida()
        {
            var visoes = new System.Collections.Generic.Dictionary<int, Partida>();
            CadaPasso(2, 700, (partida, lance) =>
            {
                foreach (var cor in partida.Ordem)
                {
                    var estado = PelaRede(partida.EstadoPara(cor));
                    if (visoes.TryGetValue(cor, out var visao)) visao.Assumir(estado);
                    else visoes[cor] = visao = Partida.Retomar(Regras, estado, null);
                    Assert.AreEqual((partida.Vez, partida.Rodada, partida.Etapa, partida.Vencedor, partida.MaximoDoAvanco), (visao.Vez, visao.Rodada, visao.Etapa, visao.Vencedor, visao.MaximoDoAvanco));
                    Assert.AreEqual(partida.Reforco?.Restam, visao.Reforco?.Restam);
                    foreach (var t in Regras.Territorios)
                        Assert.AreEqual((partida.Tabuleiro.Dono(t), partida.Tabuleiro.Exercitos(t), partida.Movimento?.Soltos(t)), (visao.Tabuleiro.Dono(t), visao.Tabuleiro.Exercitos(t), visao.Movimento?.Soltos(t)));
                    CollectionAssert.AreEqual(partida.Cartas.Mao(cor), visao.Cartas.Mao(cor));
                    Assert.AreEqual(JsonUtility.ToJson(partida.ObjetivoDe(cor)), JsonUtility.ToJson(visao.ObjetivoDe(cor)));
                    foreach (var outra in partida.Ordem) Assert.AreEqual(partida.Cartas.Mao(outra).Count, visao.Cartas.Mao(outra).Count);
                }
            });
        }

        [Test]
        public void NinguemRecebeOSegredoDoOutro() => CadaPasso(3, 400, (partida, lance) =>
        {
            if (partida.Vencedor != null) return;
            foreach (var cor in partida.Ordem)
            {
                var estado = partida.EstadoPara(cor);
                Assert.IsEmpty(estado.monte);
                Assert.IsEmpty(estado.descarte);
                foreach (var outro in estado.jogadores.Where(j => j.cor != cor))
                {
                    Assert.AreEqual(JsonUtility.ToJson(new Objetivo { secreto = true }), JsonUtility.ToJson(outro.objetivo));
                    Assert.IsTrue(outro.mao.All(c => c.simbolo == Simbolo.Virada && string.IsNullOrEmpty(c.territorio)));
                }
            }
            // A própria partida não perde nada ao mostrar a versão censurada.
            Assert.IsFalse(partida.Estado().jogadores.Any(j => j.objetivo.secreto || j.mao.Any(c => c.simbolo == Simbolo.Virada)));
        });

        [Test]
        public void QuandoAlguemVenceTudoSeAbre()
        {
            Partida fim = null;
            for (var semente = 1; fim?.Vencedor == null; semente++) CadaPasso(semente, 4000, (partida, _) => fim = partida);
            var visao = Partida.Retomar(Regras, PelaRede(fim.EstadoPara(fim.Ordem.First(cor => cor != fim.Vencedor))), null);
            Assert.AreEqual(fim.Vencedor, visao.Vencedor);
            foreach (var cor in fim.Ordem) Assert.AreEqual(JsonUtility.ToJson(fim.ObjetivoDe(cor)), JsonUtility.ToJson(visao.ObjetivoDe(cor)));
        }

        static readonly Jogada[] Tortas =
        {
            new() { tipo = (TipoDeJogada)99 },
            new() { tipo = TipoDeJogada.Reforcar, origem = "atlantida" },
            new() { tipo = TipoDeJogada.Reforcar },
            new() { tipo = TipoDeJogada.Trocar, cartas = new[] { 0, 0, 0 } },
            new() { tipo = TipoDeJogada.Trocar, cartas = new[] { -1, 90, 2 } },
            new() { tipo = TipoDeJogada.Trocar, cartas = new[] { 0, 0, 1, 2 } },
            new() { tipo = TipoDeJogada.Trocar, cartas = null },
            new() { tipo = TipoDeJogada.Atacar, origem = "brasil", destino = "" },
            new() { tipo = TipoDeJogada.Atacar, origem = "brasil", destino = "brasil", quantos = 3 },
            new() { tipo = TipoDeJogada.Avancar, quantos = -4 },
            new() { tipo = TipoDeJogada.Mover, origem = null, destino = "brasil" },
        };

        [Test]
        public void JogadaTortaERecusadaSemMudarNada([ValueSource(nameof(Tortas))] Jogada torta, [Values] Etapa etapa)
        {
            var sorte = new System.Random(4);
            var partida = Partida.Comecar(Regras, new[] { 0, 2, 5 }, sorte.Next);
            while (partida.Rodada < 4 || partida.Etapa != etapa || partida.Cartas.Mao(partida.Vez).Count < 1) partida.Jogar(Pessoa.Robo(partida, sorte), new AoAcaso(sorte));
            var antes = JsonUtility.ToJson(partida.Estado());
            Assert.Throws<JogadaInvalida>(() => partida.Jogar(torta, new AoAcaso(sorte)));
            Assert.AreEqual(antes, JsonUtility.ToJson(partida.Estado()));
        }

        [Test]
        public void AJogadaAutomaticaLevaAteAVezSeguinte([NUnit.Framework.Range(1, 5)] int semente)
        {
            var sorte = new System.Random(semente);
            var partida = Partida.Comecar(Regras, new[] { 0, 2, 5 }, sorte.Next);
            for (var vez = 0; vez < 60 && partida.Vencedor == null; vez++)
            {
                var (quem, jogadas) = (partida.Vez, 0);
                while (partida.Vez == quem && partida.Vencedor == null)
                {
                    var jogada = partida.JogadaAutomatica(sorte.Next);
                    Assert.AreNotEqual(TipoDeJogada.Atacar, jogada.tipo);
                    partida.Jogar(jogada, new AoAcaso(sorte));
                    Assert.Less(++jogadas, 200);
                }
            }
        }

        [Test]
        public void OLanceContaOAtaqueInteiroMesmoDepoisDeViajar() => CadaPasso(7, 800, (partida, lance) =>
        {
            if (lance.jogada.tipo != TipoDeJogada.Atacar) return;
            var chegou = PelaRede(lance).ataque;
            Assert.AreEqual((lance.ataque.Origem, lance.ataque.Alvo, lance.ataque.Conquistou, lance.ataque.Movidos, lance.ataque.Defensor), (chegou.Origem, chegou.Alvo, chegou.Conquistou, chegou.Movidos, chegou.Defensor));
            Assert.AreEqual(lance.ataque.Baixas, chegou.Baixas);
            Assert.AreEqual(lance.autor, partida.Tabuleiro.Dono(chegou.Origem));
        });
    }
}
