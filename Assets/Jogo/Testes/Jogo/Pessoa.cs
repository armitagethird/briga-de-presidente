using System.IO;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Dados;
using Jogo.Mapa;
using Jogo.Rede;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    /// <summary>Uma pessoa no computador dela: guarda só o que recebeu.</summary>
    public sealed class Pessoa
    {
        public static readonly Regulamento Regras = DefinicaoDeMapa.Ler(File.ReadAllText("Assets/Jogo/Mapas/tradicional.json")).Regulamento();

        public readonly Online Online;
        public readonly string Nome;
        public Sala Sala;
        public Comeco Comeco;
        public Partida Partida;
        public Lance Ultimo;
        public int[] Ausentes = { };
        public string Motivo;
        public int Enganos, Arremessos, Comecos;
        public bool Esperando;

        public Pessoa(string nome, string versao = "")
        {
            Nome = nome;
            Online = new Online(new NesteComputador(), Regras, versao, "chave de " + nome);
            Online.MudouSala += sala => (Sala, Partida) = (sala, null);
            Online.Comecou += comeco => (Comeco, Partida, Esperando, Comecos) = (comeco, Partida.Retomar(Regras, comeco.estado, null), false, Comecos + 1);
            Online.Andou += lance =>
            {
                Partida.Assumir(lance.depois);
                (Ultimo, Esperando) = (lance, false);
                Assert.AreEqual(Partida.Vencedor != null, Online.Acabou);
            };
            Online.Soltou += _ => Arremessos++;
            Online.Enganou += _ => (Enganos, Esperando) = (Enganos + 1, false);
            Online.MudouPresenca += ausentes => Ausentes = ausentes;
            Online.Saiu += motivo => Motivo = motivo;
        }

        public Escalacao.Lugar Lugar => new() { nome = Nome, cor = 2, personagem = Personagem.Topetao };
        public int Cor => Comeco.cor;
        public bool MinhaVez => Partida is { Vencedor: null } && Partida.Vez == Cor && !Esperando;

        public void Pedir(Jogada jogada)
        {
            Esperando = true;
            Online.Pedir(jogada);
        }

        /// <summary>Uma jogada razoável: ataca quando está em vantagem e junta o reforço na maior fronteira, para a partida acabar.</summary>
        public static Jogada Robo(Partida partida, System.Random sorte)
        {
            var tabuleiro = partida.Tabuleiro;
            if (partida.Etapa == Etapa.Ataque)
            {
                var ataque = (from origem in tabuleiro.Territorios
                              from alvo in tabuleiro.Territorios
                              where tabuleiro.Dono(origem) == partida.Vez && tabuleiro.PodeAtacar(origem, alvo) && tabuleiro.Exercitos(origem) > tabuleiro.Exercitos(alvo) + 1
                              select Jogada.Atacar(origem, alvo, Combate.MaximoDeDadosDeAtaque(tabuleiro.Exercitos(origem)))).FirstOrDefault();
                if (ataque != null) return ataque;
            }
            var automatica = partida.JogadaAutomatica(sorte.Next);
            return automatica.tipo != TipoDeJogada.Reforcar ? automatica : Jogada.Reforcar(tabuleiro.Territorios.Where(partida.Reforco.Pode)
                .OrderByDescending(t => tabuleiro.Territorios.Any(v => tabuleiro.SaoVizinhos(t, v) && tabuleiro.Dono(v) != partida.Vez)).ThenByDescending(tabuleiro.Exercitos).First());
        }

        public static PedidoDeArremesso Arremesso(int dados) =>
            new(Enumerable.Range(0, dados).Select(i => new Largada(new Pose(Vector3.right * i, Quaternion.identity), Vector3.forward, Vector3.up)).ToArray(), new Rect(-5f, -5f, 10f, 10f), new Vector2[2], new Rect[0], MaoDeDados.Lado, 7);
    }
}
