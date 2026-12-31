using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jogo.Mapa;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDaPartida
    {
        static readonly Regulamento Regras = DefinicaoDeMapa.Ler(File.ReadAllText("Assets/Jogo/Mapas/tradicional.json")).Regulamento();

        sealed class Combinado : ISorteio
        {
            readonly Queue<int> valores;
            public Combinado(params int[] valores) => this.valores = new Queue<int>(valores);
            public int Dado() => valores.Dequeue();
        }

        sealed class AoAcaso : ISorteio
        {
            readonly System.Random sorte;
            public AoAcaso(System.Random sorte) => this.sorte = sorte;
            public int Dado() => sorte.Next(1, 7);
        }

        static Partida Nova(int semente, params int[] cores) => Partida.Comecar(Regras, cores, new System.Random(semente).Next);

        /// <summary>Vai e volta pelo mesmo caminho do arquivo salvo.</summary>
        static Partida Reabrir(Partida partida, Action<EstadoDaPartida> mexer = null)
        {
            var estado = JsonUtility.FromJson<EstadoDaPartida>(JsonUtility.ToJson(partida.Estado()));
            mexer?.Invoke(estado);
            return Partida.Retomar(Regras, estado, new System.Random(1).Next);
        }

        /// <summary>Uma partida das cores 0, 2 e 5, nesta ordem, na vez da 0. O mapa é todo da 5, com 3 em cada país, menos o que for dito.</summary>
        static Partida Montada(Etapa etapa, Objetivo[] objetivos, params (string territorio, int dono, int exercitos)[] casas) => Reabrir(Nova(1, 0, 2, 5), estado =>
        {
            (estado.vez, estado.rodada, estado.etapa) = (0, 3, etapa);
            (estado.reforcoLivre, estado.reforcoPreso) = (etapa == Etapa.Reforco ? 3 : 0, new EstadoDaPartida.BonusPreso[0]);
            estado.jogadores = new[] { 0, 2, 5 }.Select((cor, i) => new EstadoDaPartida.Jogador { cor = cor, eliminadoPor = -1, objetivo = objetivos[i], mao = new EstadoDaPartida.CartaGuardada[0] }).ToArray();
            foreach (var casa in estado.casas)
            {
                var dita = casas.FirstOrDefault(c => c.territorio == casa.territorio);
                (casa.dono, casa.exercitos) = dita.territorio == null ? (5, 3) : (dita.dono, dita.exercitos);
                casa.soltos = etapa == Etapa.Movimento && casa.dono == 0 ? casa.exercitos - 1 : 0;
            }
        });

        static readonly Objetivo Impossivel = new() { territorios = 42 };
        static readonly Objetivo[] SemPressa = { Impossivel, Impossivel, Impossivel };

        static void ColocarTudo(Partida partida)
        {
            while (partida.Reforco.Restam > 0) partida.Reforcar(partida.Tabuleiro.Territorios.First(partida.Reforco.Pode));
        }

        [Test]
        public void SorteioDivideOMapaPorIgual([Values(3, 4)] int quantos, [NUnit.Framework.Range(1, 5)] int semente)
        {
            var partida = Nova(semente, Enumerable.Range(1, quantos).ToArray());
            var divisao = partida.Ordem.Select(j => partida.Tabuleiro.Territorios.Count(t => partida.Tabuleiro.Dono(t) == j)).ToArray();
            CollectionAssert.AreEquivalent(quantos == 3 ? new[] { 14, 14, 14 } : new[] { 11, 11, 10, 10 }, divisao);
            Assert.IsTrue(partida.Tabuleiro.Territorios.All(t => partida.Tabuleiro.Exercitos(t) == 1));
            // Com sobra, quem recebeu o último país tem um a mais e joga por último.
            if (quantos == 4) CollectionAssert.AreEqual(new[] { 10, 10, 11, 11 }, divisao);
            Assert.AreEqual((partida.Ordem[0], 1, Etapa.Reforco), (partida.Vez, partida.Rodada, partida.Etapa));
        }

        [Test]
        public void MesaErradaNaoComeca()
        {
            Assert.Throws<JogadaInvalida>(() => Nova(1, 0, 1));
            Assert.Throws<JogadaInvalida>(() => Nova(1, 0, 1, 2, 3, 4));
            Assert.Throws<JogadaInvalida>(() => Nova(1, 0, 1, 1));
        }

        [Test]
        public void CadaUmTemUmObjetivoEOsDeEliminarSoFalamDeQuemJoga()
        {
            for (var semente = 0; semente < 60; semente++)
            {
                var estado = Nova(semente, 1, 3, 4).Estado();
                Assert.AreEqual(3, estado.jogadores.Select(j => JsonUtility.ToJson(j.objetivo)).Distinct().Count());
                foreach (var jogador in estado.jogadores.Where(j => j.objetivo.eliminar)) CollectionAssert.Contains(new[] { 1, 3, 4 }, jogador.objetivo.cor);
            }
        }

        [Test]
        public void PrimeiraRodadaSoTemReforco()
        {
            var partida = Nova(3, 0, 1, 2);
            foreach (var jogador in partida.Ordem.ToArray())
            {
                Assert.AreEqual((jogador, Etapa.Reforco), (partida.Vez, partida.Etapa));
                Assert.Throws<JogadaInvalida>(partida.PassarEtapa, "falta colocar");
                ColocarTudo(partida);
                partida.PassarEtapa();
            }
            Assert.AreEqual((partida.Ordem[0], 2), (partida.Vez, partida.Rodada));
            ColocarTudo(partida);
            partida.PassarEtapa();
            Assert.AreEqual(Etapa.Ataque, partida.Etapa);
        }

        [Test]
        public void AcaoForaDaHoraERecusada()
        {
            var partida = Montada(Etapa.Reforco, SemPressa, ("brasil", 0, 5), ("congo", 2, 1));
            Assert.Throws<JogadaInvalida>(() => partida.Atacar("brasil", "colombia_venezuela", 1, new Combinado()));
            Assert.Throws<JogadaInvalida>(() => partida.Mover("brasil", "congo"));
            Assert.Throws<JogadaInvalida>(() => partida.Avancar(1));
            ColocarTudo(partida);
            partida.PassarEtapa();
            Assert.Throws<JogadaInvalida>(() => partida.Reforcar("brasil"));
            Assert.Throws<JogadaInvalida>(() => partida.TrocarCartas(new[] { 0, 1, 2 }));
            Assert.Throws<JogadaInvalida>(() => partida.Atacar("argentina_uruguai", "brasil", 1, new Combinado(6, 1)), "não é a vez do dono");
        }

        [Test]
        public void ConquistaRendeUmaCartaNoFimDaVez([Values(true, false)] bool conquista)
        {
            var partida = Montada(Etapa.Ataque, SemPressa, ("brasil", 0, 5), ("colombia_venezuela", 5, 1), ("congo", 2, 1));
            partida.Atacar("brasil", "colombia_venezuela", 1, conquista ? new Combinado(6, 1) : new Combinado(1, 6));
            partida.PassarEtapa();
            partida.PassarEtapa();
            Assert.AreEqual((2, conquista ? 1 : 0), (partida.Vez, partida.Cartas.Mao(0).Count));
        }

        [Test]
        public void AvancoVaiDeUmAteOMaximoAteAProximaAcao()
        {
            var partida = Montada(Etapa.Ataque, SemPressa, ("brasil", 0, 6), ("colombia_venezuela", 5, 1), ("argentina_uruguai", 5, 3), ("congo", 2, 1));
            Assert.AreEqual(0, partida.MaximoDoAvanco);
            partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            Assert.AreEqual((3, 3, 3), (partida.MaximoDoAvanco, partida.Tabuleiro.Exercitos("brasil"), partida.Tabuleiro.Exercitos("colombia_venezuela")));
            partida.Avancar(1);
            Assert.AreEqual((5, 1), (partida.Tabuleiro.Exercitos("brasil"), partida.Tabuleiro.Exercitos("colombia_venezuela")));
            partida.Avancar(2);
            Assert.AreEqual((4, 2), (partida.Tabuleiro.Exercitos("brasil"), partida.Tabuleiro.Exercitos("colombia_venezuela")));
            Assert.Throws<JogadaInvalida>(() => partida.Avancar(4));
            Assert.Throws<JogadaInvalida>(() => partida.Avancar(0));
            partida.Atacar("brasil", "argentina_uruguai", 1, new Combinado(1, 6, 6, 6));
            Assert.Throws<JogadaInvalida>(() => partida.Avancar(1), "já fez outra coisa");
        }

        [Test]
        public void EscolherOAvancoSobreviveAFecharOJogo()
        {
            var partida = Montada(Etapa.Ataque, SemPressa, ("brasil", 0, 6), ("colombia_venezuela", 2, 1));
            partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            partida = Reabrir(partida);
            Assert.AreEqual((3, "colombia_venezuela"), (partida.MaximoDoAvanco, partida.AlvoDoAvanco));
            partida.Avancar(1);
            Assert.AreEqual((5, 1), (partida.Tabuleiro.Exercitos("brasil"), partida.Tabuleiro.Exercitos("colombia_venezuela")));
        }

        [Test]
        public void QuemConquistouEVoltouDeOutroAvancoNaoAnda()
        {
            var partida = Montada(Etapa.Ataque, SemPressa, ("brasil", 0, 6), ("colombia_venezuela", 2, 1), ("peru_bolivia_chile", 2, 1));
            partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            partida.Atacar("colombia_venezuela", "peru_bolivia_chile", 2, new Combinado(6, 6, 1));
            partida.Avancar(1);
            partida.PassarEtapa();
            Assert.AreEqual(2, partida.Tabuleiro.Exercitos("colombia_venezuela"));
            Assert.AreEqual((0, 0), (partida.Movimento.Soltos("colombia_venezuela"), partida.Movimento.Soltos("peru_bolivia_chile")));
        }

        [Test]
        public void QuemConquistouNaoAndaDeNovo()
        {
            var partida = Montada(Etapa.Ataque, SemPressa, ("brasil", 0, 6), ("colombia_venezuela", 5, 1), ("peru_bolivia_chile", 0, 1), ("congo", 2, 1));
            partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            partida.PassarEtapa();
            Assert.AreEqual((0, 2), (partida.Movimento.Soltos("colombia_venezuela"), partida.Movimento.Soltos("brasil")));
            partida.Mover("brasil", "colombia_venezuela");
            Assert.Throws<JogadaInvalida>(() => partida.Mover("colombia_venezuela", "peru_bolivia_chile"));
        }

        [Test]
        public void EliminarPassaAsCartasEPulaAVez()
        {
            var partida = Reabrir(Montada(Etapa.Ataque, SemPressa, ("brasil", 0, 6), ("colombia_venezuela", 2, 1)), estado =>
            {
                estado.jogadores[1].mao = estado.monte.Take(2).ToArray();
                estado.monte = estado.monte.Skip(2).ToArray();
            });
            var ataque = partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            Assert.AreEqual((true, 2, 2, 0), (ataque.Eliminou, ataque.CartasTomadas, partida.Cartas.Mao(0).Count, partida.Cartas.Mao(2).Count));
            Assert.AreEqual(0, partida.EliminadoPor(2));
            partida.PassarEtapa();
            partida.PassarEtapa();
            Assert.AreEqual((5, 3), (partida.Vez, partida.Rodada));
        }

        [Test]
        public void RodadaContaCertoSemOPrimeiroDaMesa()
        {
            var partida = Reabrir(Montada(Etapa.Movimento, SemPressa, ("brasil", 2, 6)), estado =>
            {
                (estado.vez, estado.jogadores[0].eliminadoPor) = (5, 2);
                foreach (var casa in estado.casas) casa.soltos = 0;
            });
            partida.PassarEtapa();
            Assert.AreEqual((2, 4), (partida.Vez, partida.Rodada));
        }

        [Test]
        public void EliminarACorDoObjetivoVence()
        {
            var partida = Montada(Etapa.Ataque, new[] { new Objetivo { eliminar = true, cor = 2 }, Impossivel, Impossivel }, ("brasil", 0, 6), ("colombia_venezuela", 2, 1));
            Assert.IsNull(partida.Vencedor);
            partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            Assert.AreEqual(0, partida.Vencedor);
            Assert.Throws<JogadaInvalida>(partida.PassarEtapa, "a partida acabou");
        }

        [Test]
        public void EliminarASiMesmoOuQuemOutroEliminouVira24Territorios()
        {
            var objetivos = new[] { new Objetivo { eliminar = true, cor = 0 }, new Objetivo { eliminar = true, cor = 5 }, new Objetivo { eliminar = true, cor = 2 } };
            var partida = Montada(Etapa.Ataque, objetivos, ("brasil", 0, 6), ("colombia_venezuela", 2, 1));
            Assert.AreEqual(24, partida.ObjetivoDe(0).territorios);
            Assert.IsTrue(partida.ObjetivoDe(5).eliminar);
            partida.Atacar("brasil", "colombia_venezuela", 3, new Combinado(6, 6, 6, 1));
            Assert.AreEqual(24, partida.ObjetivoDe(5).territorios, "quem eliminou foi outro");
        }

        [Test]
        public void ContinentesDoObjetivoPrecisamDoTerceiroQuandoPede([Values(true, false)] bool terceiro)
        {
            var meus = Regras.Continentes.Where(c => c.Id is "europa" or "oceania" || terceiro && c.Id == "africa").SelectMany(c => c.Territorios).Where(t => t != "suecia");
            var partida = Montada(Etapa.Ataque, new[] { Regras.Objetivos[0], Impossivel, Impossivel }, meus.Select(t => (t, 0, 5)).Append(("suecia", 5, 1)).Append(("brasil", 2, 1)).ToArray());
            Assert.IsNull(partida.Vencedor);
            partida.Atacar("inglaterra", "suecia", 3, new Combinado(6, 6, 6, 1));
            Assert.AreEqual(terceiro ? 0 : (int?)null, partida.Vencedor);
        }

        [Test]
        public void DezoitoComDoisPodeSerCumpridoNoReforco()
        {
            var meus = Regras.Territorios.Take(18).ToArray();
            var partida = Montada(Etapa.Reforco, new[] { Regras.Objetivos[7], Impossivel, Impossivel }, meus.Select((t, i) => (t, 0, i == 0 ? 1 : 2)).Append((Regras.Territorios[20], 2, 1)).ToArray());
            partida.Reforcar(meus[1]);
            Assert.IsNull(partida.Vencedor);
            partida.Reforcar(meus[0]);
            Assert.AreEqual(0, partida.Vencedor);
        }

        [Test]
        public void NaVezDeOutroNinguemVence()
        {
            var partida = Montada(Etapa.Movimento, new[] { Impossivel, new Objetivo { territorios = 1 }, Impossivel }, ("brasil", 0, 6), ("congo", 2, 1));
            Assert.IsNull(partida.Vencedor);
            partida.PassarEtapa();
            Assert.AreEqual(2, partida.Vencedor, "vence quando a vez dele começa");
        }

        [Test]
        public void ObjetivosDizemOQueFazer()
        {
            string Texto(Objetivo objetivo) => objetivo.Descrever(Regras.Continentes, cor => $"Fulano {cor}");
            CollectionAssert.AreEqual(new[]
            {
                "Conquistar a Europa, a Oceania e mais um continente à sua escolha.", "Conquistar a Europa, a América do Sul e mais um continente à sua escolha.",
                "Conquistar a Ásia e a América do Sul.", "Conquistar a Ásia e a África.", "Conquistar a América do Norte e a África.", "Conquistar a América do Norte e a Oceania.",
                "Conquistar 24 territórios.", "Conquistar 18 territórios, com pelo menos 2 exércitos em cada um.",
            }, Regras.Objetivos.Select(Texto));
            Assert.AreEqual("Eliminar Fulano 3 do mapa.", Texto(new Objetivo { eliminar = true, cor = 3 }));
        }

        [Test]
        public void PartidaDeOutroMapaNaoAbre()
        {
            Assert.Throws<JogadaInvalida>(() => Reabrir(Nova(1, 0, 1, 2), estado => estado.casas[0].territorio = "atlantida"));
            Assert.Throws<JogadaInvalida>(() => Partida.Retomar(Regras, new EstadoDaPartida(), _ => 0));
        }

        /// <summary>Partidas com lances ao acaso, fechando e abrindo o arquivo no meio de qualquer etapa. Sempre há o que fazer e nada some.</summary>
        [Test]
        public void LancesAoAcasoNuncaTravamAPartida([Values(3, 4)] int quantos)
        {
            const int partidas = 15, maximoDeLances = 4000;
            for (var semente = 0; semente < partidas; semente++)
            {
                var sorte = new System.Random(semente);
                var partida = Partida.Comecar(Regras, Enumerable.Range(0, 6).OrderBy(_ => sorte.Next()).Take(quantos).ToArray(), sorte.Next);
                for (var lances = 0; partida.Vencedor == null && lances < maximoDeLances; lances++)
                {
                    if (sorte.Next(400) == 0)
                    {
                        var antes = JsonUtility.ToJson(partida.Estado());
                        partida = Partida.Retomar(Regras, JsonUtility.FromJson<EstadoDaPartida>(antes), sorte.Next);
                        Assert.AreEqual(antes, JsonUtility.ToJson(partida.Estado()), "o arquivo perdeu alguma coisa");
                    }
                    Jogar(partida, sorte);
                    if (lances % 20 == 0 || partida.Vencedor != null) Conferir(partida);
                }
            }
        }

        static void Jogar(Partida partida, System.Random sorte)
        {
            var tabuleiro = partida.Tabuleiro;
            T Um<T>(IReadOnlyList<T> opcoes) => opcoes[sorte.Next(opcoes.Count)];
            // Junta a tropa num país só da fronteira. Espalhada ao acaso, ninguém rompe a defesa e a partida não anda.
            string[] NaFronteira(string[] opcoes) => opcoes.Where(t => Regras.Fronteiras.Any(f => f.a == t && tabuleiro.Dono(f.b) != partida.Vez || f.b == t && tabuleiro.Dono(f.a) != partida.Vez)).DefaultIfEmpty(opcoes[0]).ToArray();
            switch (partida.Etapa)
            {
                case Etapa.Reforco:
                    if (partida.Cartas.Sugerir(partida.Vez, tabuleiro) is { Length: 3 } trinca) partida.TrocarCartas(trinca);
                    else if (partida.Reforco.Restam > 0) partida.Reforcar(NaFronteira(tabuleiro.Territorios.Where(partida.Reforco.Pode).ToArray()).OrderByDescending(tabuleiro.Exercitos).First());
                    else partida.PassarEtapa();
                    break;
                case Etapa.Ataque:
                    var ataques = Regras.Fronteiras.SelectMany(f => new[] { f, (f.b, f.a) })
                        .Where(f => tabuleiro.Dono(f.Item1) == partida.Vez && tabuleiro.PodeAtacar(f.Item1, f.Item2) && tabuleiro.Exercitos(f.Item1) > 2 * tabuleiro.Exercitos(f.Item2)).ToArray();
                    if (ataques.Length == 0 || sorte.Next(80) == 0) { partida.PassarEtapa(); break; }
                    var (origem, alvo) = Um(ataques);
                    partida.Atacar(origem, alvo, Combate.MaximoDeDadosDeAtaque(tabuleiro.Exercitos(origem)), new AoAcaso(sorte));
                    if (partida.Vencedor == null && partida.MaximoDoAvanco > 0) partida.Avancar(1 + sorte.Next(partida.MaximoDoAvanco));
                    break;
                default:
                    var passos = Regras.Fronteiras.SelectMany(f => new[] { f, (f.b, f.a) }).Where(f => partida.Movimento.Pode(f.Item1, f.Item2)).ToArray();
                    if (passos.Length == 0 || sorte.Next(4) == 0) partida.PassarEtapa();
                    else { var (de, para) = Um(passos); partida.Mover(de, para); }
                    break;
            }
        }

        static void Conferir(Partida partida)
        {
            var estado = partida.Estado();
            Assert.AreEqual(44, estado.monte.Length + estado.descarte.Length + estado.jogadores.Sum(j => j.mao.Length), "carta sumiu ou apareceu");
            Assert.IsTrue(estado.casas.All(c => c.exercitos >= 1 && !partida.Eliminado(c.dono)));
            Assert.IsFalse(partida.Eliminado(partida.Vez));
        }
    }
}
