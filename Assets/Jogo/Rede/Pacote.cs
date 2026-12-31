using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Jogo.Rede
{
    /// <summary>Do que uma mensagem trata, e por isso o que vem dentro dela.</summary>
    public enum Assunto : byte { Ola, Entrar, Recusa, Sala, Escolha, Comeco, Jogada, Lance, Engano, Arremesso, Presenca, Fechou }

    /// <summary>Uma mensagem como ela viaja: um byte para o assunto e o conteúdo em JSON comprimido.</summary>
    public static class Pacote
    {
        /// <summary>O maior estado de partida tem uns 8 mil caracteres. Mais do que isto é lixo, ou alguém querendo encher a memória.</summary>
        public const int Maximo = 32 * 1024, MaximoAberto = 128 * 1024;
        /// <summary>Um convidado só manda coisas pequenas, e o que ele manda volta para todos dentro de uma mensagem maior.</summary>
        public const int MaximoDoConvidado = 16 * 1024;

        public static byte[] Fechar(Assunto assunto, object conteudo)
        {
            using var saida = new MemoryStream();
            saida.WriteByte((byte)assunto);
            using (var compressor = new DeflateStream(saida, System.IO.Compression.CompressionLevel.Fastest)) compressor.Write(Encoding.UTF8.GetBytes(JsonUtility.ToJson(conteudo)));
            return saida.ToArray();
        }

        public static Assunto De(byte[] pacote) => pacote.Length > 0 && Enum.IsDefined(typeof(Assunto), pacote[0]) ? (Assunto)pacote[0] : throw new FormatException("Mensagem de assunto desconhecido.");

        /// <summary>Tudo que não abre direito vira <see cref="FormatException"/>.</summary>
        public static T Abrir<T>(byte[] pacote, int maximo = MaximoAberto) where T : class
        {
            try
            {
                using var descompressor = new DeflateStream(new MemoryStream(pacote, 1, pacote.Length - 1), CompressionMode.Decompress);
                using var aberto = new MemoryStream();
                var pedaco = new byte[4096];
                for (int lidos; (lidos = descompressor.Read(pedaco, 0, pedaco.Length)) > 0;)
                {
                    aberto.Write(pedaco, 0, lidos);
                    if (aberto.Length > maximo) throw new FormatException("Mensagem grande demais.");
                }
                return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(aberto.ToArray())) ?? throw new FormatException("Mensagem vazia.");
            }
            catch (Exception erro) when (erro is InvalidDataException or ArgumentException or IOException)
            {
                throw new FormatException($"Mensagem que não abre: {erro.Message}", erro);
            }
        }
    }
}
