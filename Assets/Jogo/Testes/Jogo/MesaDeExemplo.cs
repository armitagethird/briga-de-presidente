using System;
using System.Collections;
using System.IO;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Jogo.Testes
{
    /// <summary>
    /// Uma partida sempre igual, na quarta rodada: Iara (0), Teo (1), Dandara (2) e Otto (3), nesta ordem, na vez do Teo.
    /// Os arquivos ficam numa pasta só dos testes, para nunca encostar na partida guardada de quem joga.
    /// </summary>
    static class MesaDeExemplo
    {
        public const int Iara = 0, Teo = 1, Dandara = 2, Otto = 3;

        static readonly (string nome, Personagem personagem, string[] mao, Objetivo objetivo)[] Jogadores =
        {
            ("Iara", Personagem.Friovski, new[] { "egito", "" }, new Objetivo { continentes = new[] { "asia", "africa" } }),
            ("Teo", Personagem.Condensado, new[] { "japao", "moscou", "congo" }, new Objetivo { continentes = new[] { "america_do_norte", "oceania" } }),
            ("Dandara", Personagem.Topetao, new string[0], new Objetivo { territorios = 24 }),
            ("Otto", Personagem.Binoculo, new[] { "china", "brasil", "franca_iberia_italia", "australia", "alasca" }, new Objetivo { continentes = new[] { "europa", "america_do_sul" }, maisUm = true }),
        };

        public static Regulamento Regulamento => DefinicaoDeMapa.Ler(File.ReadAllText("Assets/Jogo/Mapas/tradicional.json")).Regulamento();
        public static VisualElement Hud => UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        public static Principal Comando => UnityEngine.Object.FindAnyObjectByType<Principal>();
        public static Mesa NaTela => UnityEngine.Object.FindAnyObjectByType<Mesa>();

        /// <summary>Abre o jogo no menu, sem nenhuma partida guardada.</summary>
        public static IEnumerator AbrirOJogo()
        {
            Arquivos.Pasta = Path.Combine(Application.temporaryCachePath, "Testes");
            if (Directory.Exists(Arquivos.Pasta)) Directory.Delete(Arquivos.Pasta, true);
            yield return Recarregar();
        }

        public static IEnumerator Recarregar()
        {
            yield return SceneManager.LoadSceneAsync("tradicional");
            yield return null;
        }

        /// <summary>Senta todo mundo à mesa, com a pessoa da vez já revelada.</summary>
        public static Mesa Comecar(Etapa etapa = Etapa.Reforco, int vez = Teo, Action<EstadoDaPartida> mexer = null)
        {
            var escalacao = new Escalacao { lugares = Jogadores.Select((j, cor) => new Escalacao.Lugar { cor = cor, nome = j.nome, personagem = j.personagem }).ToArray() };
            Comando.Jogar(escalacao, Partida.Retomar(Regulamento, Estado(etapa, vez, mexer), new System.Random(1).Next), false);
            if (NaTela.Partida.Vencedor == null) NaTela.Revelar();
            return NaTela;
        }

        static EstadoDaPartida Estado(Etapa etapa, int vez, Action<EstadoDaPartida> mexer)
        {
            var regulamento = Regulamento;
            var baralho = Cartas.Baralho(regulamento.Territorios).Select(c => new EstadoDaPartida.CartaGuardada { simbolo = c.Simbolo, territorio = c.Territorio ?? "" }).ToList();
            var estado = new EstadoDaPartida
            {
                vez = vez, rodada = 4, etapa = etapa, reforcoPreso = new EstadoDaPartida.BonusPreso[0], descarte = new EstadoDaPartida.CartaGuardada[0],
                casas = regulamento.Territorios.Select((t, i) => new EstadoDaPartida.Casa { territorio = t, dono = i * 7 % 11 % 4, exercitos = i % 6 == 2 ? 10 + i % 11 : 1 + i * 5 % 9 }).ToArray(),
                jogadores = Jogadores.Select((j, cor) => new EstadoDaPartida.Jogador { cor = cor, objetivo = j.objetivo, eliminadoPor = -1, mao = j.mao.Select(Tirar).ToArray() }).ToArray(),
            };
            mexer?.Invoke(estado);
            estado.monte = baralho.ToArray();
            var meus = estado.casas.Where(c => c.dono == vez).ToArray();
            if (etapa == Etapa.Reforco) estado.reforcoLivre = Math.Max(3, meus.Length / 2);
            if (etapa == Etapa.Movimento) foreach (var casa in meus) casa.soltos = casa.exercitos - 1;
            return estado;

            EstadoDaPartida.CartaGuardada Tirar(string territorio)
            {
                var carta = baralho.First(c => c.territorio == territorio);
                baralho.Remove(carta);
                return carta;
            }
        }

        /// <summary>Tudo de um jogador passa para outro, menos um país.</summary>
        public static void Dar(EstadoDaPartida estado, int de, int para, string menos)
        {
            foreach (var casa in estado.casas.Where(c => c.dono == de && c.territorio != menos)) (casa.dono, casa.exercitos) = (para, 2);
        }

        public static void Clicar(string botao)
        {
            using var clique = NavigationSubmitEvent.GetPooled();
            clique.target = Hud.Q<Button>(botao);
            Hud.Q<Button>(botao).SendEvent(clique);
        }

        public static string Texto(string nome) => Hud.Q<Label>(nome).text;
    }
}
