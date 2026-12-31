using System;
using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    /// <summary>O que um jogador precisa fazer para vencer. Vale o que estiver preenchido: continentes, territórios ou eliminar uma cor.</summary>
    [Serializable]
    public sealed class Objetivo
    {
        public string[] continentes = { };
        /// <summary>Além dos continentes citados, mais um qualquer.</summary>
        public bool maisUm;
        public int territorios;
        /// <summary>Quantos exércitos cada um desses territórios precisa ter.</summary>
        public int exercitos = 1;
        public bool eliminar;
        public int cor;
        /// <summary>É de outra pessoa: daqui não dá para saber qual é, nem se foi cumprido.</summary>
        public bool secreto;

        public bool Cumprido(Partida partida, int jogador)
        {
            if (secreto) return false;
            if (eliminar) return partida.EliminadoPor(cor) == jogador;
            var tabuleiro = partida.Tabuleiro;
            if (continentes.Length == 0) return tabuleiro.Territorios.Count(t => tabuleiro.Dono(t) == jogador && tabuleiro.Exercitos(t) >= exercitos) >= territorios;
            var fechados = partida.Regulamento.Continentes.Where(c => c.Territorios.All(t => tabuleiro.Dono(t) == jogador)).Select(c => c.Id).ToArray();
            return continentes.All(fechados.Contains) && fechados.Length >= continentes.Length + (maisUm ? 1 : 0);
        }

        public string Descrever(IReadOnlyList<Continente> todos, Func<int, string> nome)
        {
            if (eliminar) return $"Eliminar {nome(cor)} do mapa.";
            if (continentes.Length == 0) return $"Conquistar {territorios} territórios{(exercitos > 1 ? $", com pelo menos {exercitos} exércitos em cada um" : "")}.";
            var partes = continentes.Select(id => $"a {todos.First(c => c.Id == id).Nome}").ToList();
            if (maisUm) partes.Add("mais um continente à sua escolha");
            return $"Conquistar {string.Join(", ", partes.Take(partes.Count - 1))} e {partes[^1]}.";
        }
    }
}
