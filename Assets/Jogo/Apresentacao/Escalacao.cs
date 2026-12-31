using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Jogo.Mapa;

namespace Jogo.Apresentacao
{
    /// <summary>Quem senta à mesa. O comandante é escolhido aqui e fica até o fim da partida. Cor e comandante nunca se repetem.</summary>
    [Serializable]
    public sealed class Escalacao
    {
        [Serializable]
        public sealed class Lugar
        {
            public int cor;
            public string nome;
            public Personagem personagem;
        }

        public const int Cores = 6, LimiteDoNome = 12;
        static readonly int Personagens = Enum.GetValues(typeof(Personagem)).Length;
        static readonly Personagem[] Preferidos = { Personagem.Friovski, Personagem.Condensado, Personagem.Topetao, Personagem.Binoculo };

        Lugar[] antesDeTirar = { };
        public Lugar[] lugares = { };

        public static Escalacao Nova(int quantos)
        {
            var escalacao = new Escalacao();
            escalacao.Mudar(quantos);
            return escalacao;
        }

        /// <summary>Põe ou tira lugares do fim, sem mexer em quem já está. Quem sai e volta traz o que escolheu, se ninguém pegou.</summary>
        public void Mudar(int quantos)
        {
            if (quantos < lugares.Length) antesDeTirar = lugares;
            var lista = lugares.Take(quantos).ToList();
            while (lista.Count < quantos)
            {
                var velho = antesDeTirar.ElementAtOrDefault(lista.Count);
                lugares = lista.ToArray();
                lista.Add(Vaga(velho?.nome ?? $"Jogador {lista.Count + 1}", velho?.cor ?? 0, velho?.personagem ?? Preferidos[0]));
            }
            lugares = lista.ToArray();
        }

        /// <summary>Um lugar novo para quem chega: o que ele prefere, se ninguém pegou, ou o primeiro livre.</summary>
        public Lugar Vaga(string nome, int cor, Personagem personagem)
        {
            int[] livres = Enumerable.Range(0, Cores).Where(c => lugares.All(l => l.cor != c)).ToArray();
            var comandantes = Preferidos.Concat(Enumerable.Range(0, Personagens).Select(i => (Personagem)i)).Where(p => lugares.All(l => l.personagem != p)).ToArray();
            return new Lugar
            {
                nome = Limpar(nome),
                cor = livres.Contains(cor) ? cor : livres[0],
                personagem = comandantes.Contains(personagem) ? personagem : comandantes[0],
            };
        }

        /// <summary>O nome de alguém de fora vira texto simples: sem marcas de formatação nem caracteres invisíveis, e no tamanho certo.</summary>
        public static string Limpar(string nome)
        {
            var limpo = Regex.Replace(nome ?? "", @"[<>\\\p{C}]", "");
            return limpo.Length > LimiteDoNome ? limpo[..LimiteDoNome] : limpo;
        }

        /// <summary>Vai para o próximo comandante livre, para a frente ou para trás.</summary>
        public void TrocarPersonagem(int lugar, int passo)
        {
            var novo = lugares[lugar].personagem;
            do novo = (Personagem)(((int)novo + passo + Personagens) % Personagens);
            while (lugares.Any(l => l != lugares[lugar] && l.personagem == novo));
            lugares[lugar].personagem = novo;
        }

        /// <summary>Se a cor já tem dono, os dois trocam.</summary>
        public void EscolherCor(int lugar, int cor)
        {
            if (lugares.FirstOrDefault(l => l.cor == cor) is { } outro) outro.cor = lugares[lugar].cor;
            lugares[lugar].cor = cor;
        }

        public string Nome(int cor) => lugares.First(l => l.cor == cor).nome;

        /// <summary>O que impede a partida de começar, ou nulo.</summary>
        public string Falta() =>
            lugares.Any(l => string.IsNullOrWhiteSpace(l.nome)) ? "Falta um nome"
            : Repete(lugares.Select(l => l.nome.Trim().ToLowerInvariant())) ? "Nomes iguais" : null;

        /// <summary>Pela rede ninguém pode corrigir o nome do outro: o vazio vira "Jogador 2", e o repetido ganha um número.</summary>
        public void CompletarNomes()
        {
            for (var i = 0; i < lugares.Length; i++)
            {
                var nome = lugares[i].nome.Trim();
                if (nome == "") nome = $"Jogador {i + 1}";
                var unico = nome;
                for (var n = 2; lugares.Take(i).Any(l => l.nome.Equals(unico, StringComparison.OrdinalIgnoreCase)); n++) unico = $"{nome[..Math.Min(nome.Length, LimiteDoNome - 2)]} {n}";
                lugares[i].nome = unico;
            }
        }

        /// <summary>Se uma mesa que veio do disco ou de outro computador faz sentido.</summary>
        public bool Confere(int minimo, int maximo) =>
            lugares != null && lugares.Length >= minimo && lugares.Length <= maximo
            && lugares.All(l => l.cor is >= 0 and < Cores && Enum.IsDefined(typeof(Personagem), l.personagem) && l.nome is { Length: <= LimiteDoNome })
            && !Repete(lugares.Select(l => l.cor)) && !Repete(lugares.Select(l => l.personagem));

        static bool Repete<T>(IEnumerable<T> valores)
        {
            var vistos = new HashSet<T>();
            return !valores.All(vistos.Add);
        }
    }
}
