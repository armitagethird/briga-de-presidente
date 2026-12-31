using System;
using System.IO;
using System.Text;
using System.Threading;
using Jogo.Regras;
using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>A partida em andamento e a última mesa, guardadas no computador de quem joga.</summary>
    public static class Arquivos
    {
        [Serializable]
        public sealed class Guardada
        {
            public int versao;
            /// <summary>Só na partida pela rede: a mesa, e o hash do passe de cada lugar.</summary>
            public string mesa;
            public string[] donos;
            public Escalacao escalacao;
            public EstadoDaPartida partida;
        }

        const int Versao = 1, TentativasDeLeitura = 5, EntreTentativas = 100;

        /// <summary>Não depende do nome do jogo, que ainda pode mudar sem ninguém perder a partida.</summary>
        public static string Pasta { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JogoDeTerritorios");

        static string CaminhoDaSala => Path.Combine(Pasta, "sala.json");
        static string CaminhoDaChave => Path.Combine(Pasta, "chave.txt");

        public static bool HaPartida => File.Exists(CaminhoDaPartida);
        public static bool HaSala => File.Exists(CaminhoDaSala);

        static string CaminhoDaPartida => Path.Combine(Pasta, "partida.json");
        static string CaminhoDaMesa => Path.Combine(Pasta, "mesa.json");

        public static bool GravarPartida(Escalacao escalacao, Partida partida) =>
            Gravar(CaminhoDaPartida, new Guardada { escalacao = escalacao, partida = partida.Estado() });

        /// <summary>A partida pela rede, no computador do anfitrião. Leva os segredos de todos.</summary>
        public static bool GravarSala(Guardada guardada) => Gravar(CaminhoDaSala, guardada);

        static bool Gravar(string caminho, Guardada guardada)
        {
            guardada.versao = Versao;
            return Gravar(caminho, JsonUtility.ToJson(guardada));
        }

        public static void GravarMesa(Escalacao escalacao) => Gravar(CaminhoDaMesa, JsonUtility.ToJson(escalacao));

        /// <summary>Nulo se não houver ou não abrir, e aí <paramref name="problema"/> diz por quê. O que não abre é posto de lado, e não apagado.</summary>
        public static (Escalacao escalacao, Partida partida)? LerPartida(Regulamento regulamento, Func<int, int> sortear, out string problema)
        {
            return Abrir(CaminhoDaPartida, regulamento, sortear, out problema) is var (guardada, partida) ? (guardada.escalacao, partida) : null;
        }

        public static (Guardada guardada, Partida partida)? LerSala(Regulamento regulamento, Func<int, int> sortear, out string problema)
        {
            var sala = Abrir(CaminhoDaSala, regulamento, sortear, out problema);
            return sala is var (guardada, _) && guardada.donos?.Length == guardada.escalacao.lugares.Length && !string.IsNullOrEmpty(guardada.mesa) ? sala : null;
        }

        static (Guardada guardada, Partida partida)? Abrir(string caminho, Regulamento regulamento, Func<int, int> sortear, out string problema)
        {
            problema = null;
            if (!File.Exists(caminho)) return null;
            if (Ler(caminho) is not { } texto)
            {
                problema = "A partida guardada está em uso por outro programa. Feche-o e abra o jogo de novo.";
                return null;
            }
            try
            {
                var guardada = JsonUtility.FromJson<Guardada>(texto);
                if (guardada.versao != Versao) throw new JogadaInvalida($"Versão {guardada.versao}, e esta lê a {Versao}.");
                var partida = Partida.Retomar(regulamento, guardada.partida, sortear);
                if (!guardada.escalacao.Confere(partida.Ordem.Count, partida.Ordem.Count)) throw new JogadaInvalida("A mesa guardada não confere.");
                foreach (var cor in partida.Ordem) guardada.escalacao.Nome(cor);
                return (guardada, partida);
            }
            // O arquivo pode ter qualquer coisa dentro, e um arquivo ruim não pode impedir o jogo de abrir.
            catch (Exception erro)
            {
                Debug.LogWarning($"Não deu para abrir {caminho}: {erro}");
                problema = "Havia uma partida guardada que esta versão não consegue abrir.";
                PorDeLado(caminho);
                return null;
            }
        }

        /// <summary>Um antivírus ou uma cópia de segurança seguram o arquivo por um instante. Nulo se não soltarem.</summary>
        static string Ler(string caminho)
        {
            for (var tentativa = 1; ; tentativa++)
                try
                {
                    return File.ReadAllText(caminho);
                }
                catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning($"Não deu para ler {caminho}: {erro.Message}");
                    if (tentativa == TentativasDeLeitura) return null;
                    Thread.Sleep(EntreTentativas);
                }
        }

        /// <summary>Nulo se não houver ou não servir.</summary>
        public static Escalacao LerMesa(int minimo, int maximo)
        {
            if (!File.Exists(CaminhoDaMesa)) return null;
            try
            {
                var escalacao = JsonUtility.FromJson<Escalacao>(File.ReadAllText(CaminhoDaMesa));
                return escalacao.Confere(minimo, maximo) ? escalacao : null;
            }
            catch (Exception erro)
            {
                Debug.LogWarning($"Não deu para abrir {CaminhoDaMesa}: {erro}");
                return null;
            }
        }

        public static void ApagarPartida() => Apagar(CaminhoDaPartida);

        public static void ApagarSala() => Apagar(CaminhoDaSala);

        /// <summary>Um número ao acaso, só deste computador. Prova, em cada mesa, qual lugar é o dele.</summary>
        public static string Chave()
        {
            if (File.Exists(CaminhoDaChave) && Ler(CaminhoDaChave) is { Length: > 0 } chave) return chave;
            var nova = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            Gravar(CaminhoDaChave, nova);
            return nova;
        }

        static void Apagar(string caminho)
        {
            try
            {
                File.Delete(caminho);
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Não deu para apagar {caminho}: {erro.Message}");
            }
        }

        static void PorDeLado(string caminho)
        {
            var destino = Path.Combine(Pasta, $"{Path.GetFileNameWithoutExtension(caminho)}-que-nao-abriu.json");
            try
            {
                File.Delete(destino);
                File.Move(caminho, destino);
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Não deu para pôr {caminho} de lado: {erro.Message}");
            }
        }

        /// <summary>Escreve ao lado e troca de uma vez: faltar luz no meio não estraga o arquivo que já existia.</summary>
        static bool Gravar(string caminho, string texto)
        {
            var novo = caminho + ".novo";
            try
            {
                Directory.CreateDirectory(Pasta);
                using (var arquivo = File.Create(novo))
                {
                    arquivo.Write(Encoding.UTF8.GetBytes(texto));
                    // Sem isto o Windows pode trocar o nome antes de o texto chegar ao disco.
                    arquivo.Flush(true);
                }
                if (File.Exists(caminho)) File.Replace(novo, caminho, null);
                else File.Move(novo, caminho);
                return true;
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Não deu para gravar {caminho}: {erro.Message}");
                return false;
            }
        }
    }
}
