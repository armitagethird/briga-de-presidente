using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Jogo.Apresentacao;
using Jogo.Dados;
using Jogo.Rede;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    /// <summary>Vários jogos ligados pela rede deste computador, sem telas.</summary>
    public sealed class TestesDoOnline
    {
        static Regulamento Regras => Pessoa.Regras;

        readonly List<Pessoa> gente = new();
        string pastaAntes;

        [SetUp]
        public void Preparar()
        {
            pastaAntes = Arquivos.Pasta;
            Arquivos.Pasta = Path.Combine(Application.temporaryCachePath, "TestesDoOnline", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void Arrumar()
        {
            foreach (var pessoa in gente) pessoa.Online.Dispose();
            gente.Clear();
            if (Directory.Exists(Arquivos.Pasta)) Directory.Delete(Arquivos.Pasta, true);
            Arquivos.Pasta = pastaAntes;
        }

        Pessoa Chega(string nome, string versao = "")
        {
            var pessoa = new Pessoa(nome, versao);
            gente.Add(pessoa);
            return pessoa;
        }

        /// <summary>Todos andam juntos até acontecer, ou o teste falha.</summary>
        void Ate(Func<bool> aconteceu, string oQue, float segundos = 5f)
        {
            for (var prazo = Time.realtimeSinceStartup + segundos; !aconteceu(); Thread.Sleep(1))
            {
                foreach (var pessoa in gente.ToArray()) pessoa.Online.Andar();
                if (Time.realtimeSinceStartup > prazo) Assert.Fail($"Não aconteceu: {oQue}. {string.Join("; ", gente.Select(p => $"{p.Nome} {p.Online.Situacao} {p.Motivo}"))}");
            }
        }

        void Rodar(int quadros)
        {
            for (var i = 0; i < quadros; i++, Thread.Sleep(1))
                foreach (var pessoa in gente.ToArray()) pessoa.Online.Andar();
        }

        Pessoa[] NaSala(params string[] nomes)
        {
            var dono = Chega(nomes[0]);
            _ = dono.Online.Criar(dono.Lugar, null);
            Ate(() => dono.Sala != null, "o anfitrião sentar");
            foreach (var nome in nomes.Skip(1))
            {
                var outra = Chega(nome);
                _ = outra.Online.Entrar(dono.Online.Codigo, outra.Lugar);
                Ate(() => outra.Sala != null, nome + " sentar");
            }
            Ate(() => gente.All(p => p.Sala.escalacao.lugares.Length == nomes.Length), "todos verem todos");
            return gente.ToArray();
        }

        Pessoa[] Jogando(params string[] nomes)
        {
            var mesa = NaSala(nomes);
            Assert.IsTrue(mesa[0].Online.Comecar());
            Ate(() => mesa.All(p => p.Partida != null), "a partida começar");
            return mesa;
        }

        [Test]
        public void NaSalaCadaUmMexeSoNoSeuLugar()
        {
            var mesa = NaSala("Ana", "Beto", "Caio");
            CollectionAssert.AreEqual(new[] { "Ana", "Beto", "Caio" }, mesa[1].Sala.escalacao.lugares.Select(l => l.nome));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, mesa.Select(p => p.Sala.meu));
            Assert.AreEqual(3, mesa[0].Sala.escalacao.lugares.Select(l => l.cor).Distinct().Count(), "todos queriam a cor 2");
            Assert.AreEqual(3, mesa[0].Sala.escalacao.lugares.Select(l => l.personagem).Distinct().Count());

            var corDaAna = mesa[0].Sala.escalacao.lugares[0].cor;
            mesa[1].Online.Escolher(new Escolha { mudaNome = true, nome = "<b>Bê</b>\n de nome comprido", cor = corDaAna, passo = 1 });
            Ate(() => mesa.All(p => p.Sala.escalacao.lugares[1].nome == "bBê/b de nom"), "o nome novo chegar limpo a todos");
            Assert.AreEqual(corDaAna, mesa[2].Sala.escalacao.lugares[0].cor, "a cor da Ana é da Ana");
            mesa[1].Online.Escolher(new Escolha { cor = 5 });
            Ate(() => mesa.All(p => p.Sala.escalacao.lugares[1].cor == 5), "a cor livre valer");
        }

        [Test]
        public void SalaCheiaEVersaoDiferenteSaoRecusadasComMotivo()
        {
            var mesa = NaSala("Ana", "Beto", "Caio", "Duda");
            var quinta = Chega("Eva");
            _ = quinta.Online.Entrar(mesa[0].Online.Codigo, quinta.Lugar);
            Ate(() => quinta.Motivo != null, "a recusa");
            StringAssert.Contains("cheia", quinta.Motivo);
            Assert.AreEqual(Situacao.Fora, quinta.Online.Situacao);
            gente.Clear();

            var dono = Chega("Ana", "v1");
            _ = dono.Online.Criar(dono.Lugar, null);
            Ate(() => dono.Sala != null, "o anfitrião sentar");
            var velho = Chega("Beto", "v0");
            _ = velho.Online.Entrar(dono.Online.Codigo, velho.Lugar);
            Ate(() => velho.Motivo != null, "a recusa");
            StringAssert.Contains("versões", velho.Motivo);
            foreach (var pessoa in mesa.Append(quinta)) pessoa.Online.Dispose();
        }

        [Test]
        public void CodigoErradoDizPorque()
        {
            var perdido = Chega("Beto");
            _ = perdido.Online.Entrar("sumiu", perdido.Lugar);
            StringAssert.Contains("código", perdido.Motivo);
            Assert.AreEqual(Situacao.Fora, perdido.Online.Situacao);
        }

        [Test]
        public void QuemSaiDaSalaLiberaOLugar()
        {
            var mesa = NaSala("Ana", "Beto", "Caio");
            mesa[1].Online.Sair();
            Ate(() => mesa[0].Sala.escalacao.lugares.Length == 2 && mesa[2].Sala.meu == 1, "o lugar sumir");
            Assert.IsFalse(mesa[0].Online.Comecar(), "com dois não dá");
        }

        [Test]
        public void TodosVeemOMesmoMapaMesmoComQuedasNoMeio()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            var sorte = new System.Random(5);
            var codigo = mesa[0].Online.Codigo;
            for (int jogadas = 0, quedas = 0; quedas < 6 && mesa[0].Partida.Vencedor == null;)
            {
                Ate(() => mesa.Any(p => p.MinhaVez || p.Partida.Vencedor != null), "alguém poder jogar");
                if (mesa.FirstOrDefault(p => p.MinhaVez) is not { } quem) break;
                quem.Pedir(Pessoa.Robo(quem.Partida, sorte));
                if (++jogadas % 60 != 0) continue;
                // Alguém fecha o jogo com a jogada ainda no caminho e volta pelo mesmo código.
                var caiu = mesa[1 + quedas++ % 2];
                caiu.Online.Sair();
                caiu.Partida = null;
                Ate(() => mesa[0].Ausentes.Contains(caiu.Cor), "a queda aparecer");
                _ = caiu.Online.Entrar(codigo, caiu.Lugar);
                Ate(() => caiu.Partida != null && mesa[0].Ausentes.Length == 0, "voltar ao lugar");
            }
            Rodar(60);
            foreach (var t in Regras.Territorios) Assert.AreEqual(1, mesa.Select(p => (p.Partida.Tabuleiro.Dono(t), p.Partida.Tabuleiro.Exercitos(t))).Distinct().Count(), t);
        }

        [Test]
        public void QuandoAlguemVenceTodosVeemOsObjetivosEOAnfitriaoPodeSair()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            foreach (var pessoa in mesa) pessoa.Online.Sair();
            var (guardada, partida) = Arquivos.LerSala(Regras, new System.Random(1).Next, out _).Value;
            var estado = partida.Estado();
            estado.jogadores.First(j => j.cor == estado.vez).objetivo = new Objetivo { territorios = 1, exercitos = 4 };
            foreach (var pessoa in mesa) pessoa.Partida = null;
            _ = mesa[0].Online.Criar(mesa[0].Lugar, (guardada, Partida.Retomar(Regras, estado, new System.Random(1).Next)));
            Ate(() => mesa[0].Partida != null, "a sala reabrir");
            foreach (var pessoa in mesa.Skip(1)) _ = pessoa.Online.Entrar(mesa[0].Online.Codigo, pessoa.Lugar);
            Ate(() => mesa.All(p => p.Partida != null), "todos voltarem");
            foreach (var pessoa in mesa) pessoa.Motivo = null;
            while (mesa[0].Partida.Vencedor == null)
            {
                Ate(() => mesa.Any(p => p.MinhaVez || p.Partida.Vencedor != null), "alguém poder jogar");
                if (mesa.FirstOrDefault(p => p.MinhaVez) is { } quem) quem.Pedir(Pessoa.Robo(quem.Partida, new System.Random(1)));
            }
            Ate(() => mesa.All(p => p.Partida.Vencedor == estado.vez), "todos verem o fim");
            foreach (var pessoa in mesa)
                foreach (var cor in pessoa.Partida.Ordem) Assert.IsFalse(pessoa.Partida.ObjetivoSorteado(cor).secreto);
            mesa[0].Online.Sair();
            Rodar(60);
            Assert.IsTrue(mesa.Skip(1).All(p => p.Motivo == null), "ninguém é tirado da tela do fim");
        }

        [Test]
        public void JogarDeNovoLevaDeVoltaASalaSemQuemJaSaiu()
        {
            var mesa = Jogando("Ana", "Beto", "Caio", "Duda");
            mesa[2].Online.Sair();
            Ate(() => mesa[0].Ausentes.Length == 1, "a queda aparecer");
            mesa[0].Online.VoltarASala();
            Ate(() => new[] { mesa[0], mesa[1], mesa[3] }.All(p => p.Partida == null && p.Sala.escalacao.lugares.Length == 3), "todos na sala");
            Assert.IsNull(Arquivos.LerSala(Regras, _ => 0, out _));
            Assert.IsTrue(mesa[0].Online.Comecar());
            Ate(() => mesa[1].Partida != null && mesa[3].Partida != null, "a outra partida começar");
        }

        [Test]
        public void CliqueRepetidoNaoValeDuasVezesEForaDaVezNaoVale()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            var quem = mesa.First(p => p.MinhaVez);
            var restam = quem.Partida.Reforco.Restam;
            var jogada = quem.Partida.JogadaAutomatica(new System.Random(1).Next);
            for (var i = 0; i < 3; i++) quem.Online.Pedir(jogada);
            foreach (var outra in mesa.Where(p => p != quem)) outra.Online.Pedir(jogada);
            Ate(() => mesa.All(p => p.Partida.Reforco.Restam < restam) && mesa.Sum(p => p.Enganos) == 4, "um valer e quatro serem recusados");
            Rodar(30);
            Assert.AreEqual(restam - 1, quem.Partida.Reforco.Restam);
        }

        [Test]
        public void OAnfitriaoPassaAVezDeQuemCaiu()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            while (mesa[0].MinhaVez || mesa[0].Partida.Vez == mesa[0].Cor)
            {
                if (mesa[0].MinhaVez) mesa[0].Pedir(mesa[0].Partida.JogadaAutomatica(new System.Random(1).Next));
                Rodar(1);
            }
            var quem = mesa.First(p => p.Cor == mesa[0].Partida.Vez);
            quem.Online.Sair();
            Ate(() => mesa[0].Ausentes.Contains(quem.Cor), "a queda aparecer");
            mesa[0].Online.PassarAVez(quem.Cor);
            Ate(() => mesa.Where(p => p != quem).All(p => p.Partida.Vez != quem.Cor), "a vez passar para todos");
        }

        [Test]
        public void OArremessoChegaUmaVezSoAQuemAssiste()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            var sorte = new System.Random(2);
            var prazo = Time.realtimeSinceStartup + 10f;
            while (mesa[0].Ultimo?.jogada.tipo != TipoDeJogada.Atacar && Time.realtimeSinceStartup < prazo)
            {
                if (mesa.FirstOrDefault(p => p.MinhaVez) is { } quem) quem.Pedir(Pessoa.Robo(quem.Partida, sorte));
                Rodar(1);
            }
            Ate(() => mesa.All(p => p.Ultimo?.jogada.tipo == TipoDeJogada.Atacar), "todos verem o ataque");
            var ataque = mesa[0].Ultimo;
            var atacante = mesa.First(p => p.Cor == ataque.autor);
            var arremesso = Pessoa.Arremesso(ataque.ataque.Ataque.Length + ataque.ataque.Defesa.Length);
            foreach (var outra in mesa.Where(p => p != atacante)) outra.Online.Arremessar(arremesso);
            Rodar(30);
            Assert.AreEqual(0, mesa.Sum(p => p.Arremessos), "só quem atacou arremessa");
            atacante.Online.Arremessar(arremesso);
            atacante.Online.Arremessar(arremesso);
            Ate(() => mesa.Where(p => p != atacante).All(p => p.Arremessos == 1), "o arremesso chegar");
            Rodar(30);
            Assert.AreEqual((0, 2), (atacante.Arremessos, mesa.Sum(p => p.Arremessos)));
        }

        [Test]
        public void SegundaJanelaTomaOLugarDaPrimeiraSemBriga()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            var outra = new Pessoa("Beto");
            gente.Add(outra);
            _ = outra.Online.Entrar(mesa[0].Online.Codigo, outra.Lugar);
            Ate(() => outra.Partida != null && mesa[1].Motivo != null, "a segunda entrar e a primeira sair");
            StringAssert.Contains("outra janela", mesa[1].Motivo);
            Rodar(60);
            Assert.AreEqual((Situacao.Fora, Situacao.Dentro, 1), (mesa[1].Online.Situacao, outra.Online.Situacao, outra.Comecos));
        }

        [Test]
        public void OAnfitriaoFechaEReabreComTodosNosSeusLugares()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            var sorte = new System.Random(3);
            for (var i = 0; i < 200; i++)
            {
                if (mesa.FirstOrDefault(p => p.MinhaVez) is { } quem) quem.Pedir(Pessoa.Robo(quem.Partida, sorte));
                Rodar(1);
            }
            Ate(() => mesa.All(p => !p.Esperando), "as jogadas assentarem");
            Rodar(20);
            var antes = mesa.Select(p => JsonUtility.ToJson(p.Partida.EstadoPara(p.Cor))).ToArray();
            mesa[0].Online.Sair();
            Ate(() => mesa.Skip(1).All(p => p.Motivo != null), "o aviso chegar");
            StringAssert.Contains("Ana fechou", mesa[1].Motivo);

            var guardada = Arquivos.LerSala(Regras, sorte.Next, out var problema);
            Assert.IsNull(problema);
            mesa[0].Partida = null;
            _ = mesa[0].Online.Criar(mesa[0].Lugar, guardada);
            Ate(() => mesa[0].Partida != null, "a sala reabrir");
            // Voltam fora de ordem, e mesmo assim cada um no seu lugar.
            foreach (var outra in new[] { mesa[2], mesa[1] })
            {
                outra.Partida = null;
                _ = outra.Online.Entrar(mesa[0].Online.Codigo, outra.Lugar);
                Ate(() => outra.Partida != null, "voltar");
            }
            for (var i = 0; i < 3; i++) Assert.AreEqual(antes[i], JsonUtility.ToJson(mesa[i].Partida.EstadoPara(mesa[i].Cor)));

            var estranho = Chega("Zeca");
            _ = estranho.Online.Entrar(mesa[0].Online.Codigo, estranho.Lugar);
            Ate(() => estranho.Motivo != null, "a recusa de quem não estava");
            StringAssert.Contains("já começou", estranho.Motivo);
        }

        [Test]
        public void AVisaoDeUmJogadorNaoViraPartida()
        {
            var visao = Partida.Comecar(Regras, new[] { 0, 1, 2 }, new System.Random(1).Next).EstadoPara(0);
            Assert.Throws<JogadaInvalida>(() => Partida.Retomar(Regras, visao, new System.Random(1).Next));
        }

        [Test]
        public void LixoNaRedeDerrubaSoQuemMandou()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            var sorte = new System.Random(9);
            var bomba = Pacote.Fechar(Assunto.Entrar, new Aviso { texto = new string('a', Pacote.MaximoAberto * 4) });
            Assert.Less(bomba.Length, Pacote.Maximo, "a bomba cabe na rede");
            Assert.Throws<FormatException>(() => Pacote.Abrir<Aviso>(bomba));
            var lixos = new List<byte[]> { bomba, new byte[] { 200 }, new byte[] { (byte)Assunto.Jogada }, new byte[] { (byte)Assunto.Entrar, 1, 2, 3 } };
            lixos.AddRange(new[] { "", "null", "[]", "{", "{\"passe\":5}", "{\"versao\":\"\",\"passe\":\"curto\"}" }.Select(texto => Embrulhar(Assunto.Entrar, texto)));
            for (var i = 0; i < 10; i++) lixos.Add(Enumerable.Range(0, sorte.Next(1, 300)).Select(_ => (byte)sorte.Next(256)).ToArray());
            var conta = 0;
            foreach (var lixo in lixos)
            {
                var intruso = Linha.Ligar(null, ushort.Parse(mesa[0].Online.Codigo));
                var recusado = false;
                intruso.Entrou += _ => intruso.Enviar(Linha.DoAnfitriao, lixo);
                intruso.Chegou += (_, pacote) => recusado |= Pacote.De(pacote) == Assunto.Recusa;
                for (var i = 0; i < 400 && !recusado; i++)
                {
                    intruso.Andar();
                    Rodar(1);
                }
                if (recusado) conta++;
                intruso.Dispose();
            }
            // Lixo que por acaso cai num assunto sem lugar na mesa é só ignorado.
            Assert.GreaterOrEqual(conta, 10);
            Assert.IsTrue(mesa.All(p => p.Online.Situacao == Situacao.Dentro));
            var quem = mesa.First(p => p.MinhaVez);
            quem.Pedir(quem.Partida.JogadaAutomatica(sorte.Next));
            Ate(() => mesa.All(p => p.Ultimo != null), "a partida continuar");
        }

        static byte[] Embrulhar(Assunto assunto, string json)
        {
            using var saida = new MemoryStream();
            saida.WriteByte((byte)assunto);
            using (var compressor = new System.IO.Compression.DeflateStream(saida, System.IO.Compression.CompressionLevel.Fastest)) compressor.Write(Encoding.UTF8.GetBytes(json));
            return saida.ToArray();
        }

        [Test]
        public void TextoGiganteNumaJogadaValidaNaoChegaAosOutros()
        {
            var mesa = Jogando("Ana", "Beto", "Caio");
            while (!mesa[1].MinhaVez)
            {
                if (mesa.FirstOrDefault(p => p.MinhaVez) is { } quem) quem.Pedir(quem.Partida.JogadaAutomatica(new System.Random(1).Next));
                Rodar(1);
            }
            var sorte = new System.Random(2);
            var jogada = mesa[1].Partida.JogadaAutomatica(sorte.Next);
            jogada.destino = string.Concat(Enumerable.Range(0, 30000).Select(_ => (char)sorte.Next('0', 'z')));
            var visto = mesa[2].Ultimo;
            mesa[1].Pedir(jogada);
            Ate(() => mesa[1].Motivo != null, "a recusa");
            Assert.AreSame(visto, mesa[2].Ultimo);
            Assert.AreEqual(Situacao.Dentro, mesa[2].Online.Situacao);
        }

        [Test]
        public void MexerSemPararNaSalaNaoInundaOsOutros()
        {
            var mesa = NaSala("Ana", "Beto", "Caio");
            var salas = 0;
            mesa[2].Online.MudouSala += _ => salas++;
            for (var i = 0; i < 201; i++) mesa[1].Online.Escolher(new Escolha { mudaNome = true, nome = $"B{i}", passo = 1 });
            Ate(() => mesa[2].Sala.escalacao.lugares[1].nome == "B200", "a última escolha chegar");
            Assert.Less(salas, 20);
        }

        [Test]
        public void NomeVazioOuRepetidoNaoImpedeOComeco()
        {
            var mesa = NaSala("Ana", "Beto", "Caio", "Mariazinha99");
            mesa[1].Online.Escolher(new Escolha { mudaNome = true, nome = " " });
            mesa[2].Online.Escolher(new Escolha { mudaNome = true, nome = "mariazinha99" });
            Ate(() => mesa[0].Sala.escalacao.lugares[2].nome == "mariazinha99", "os nomes mudarem");
            Assert.IsTrue(mesa[0].Online.Comecar());
            Ate(() => mesa.All(p => p.Partida != null), "a partida começar");
            CollectionAssert.AreEqual(new[] { "Ana", "Jogador 2", "mariazinha99", "Mariazinha 2" }, mesa[3].Comeco.escalacao.lugares.Select(l => l.nome));
        }

        /// <summary>O que um anfitrião com o jogo adulterado consegue fazer com quem entra.</summary>
        [Test]
        public void AnfitriaoMalucoSoTiraOConvidadoDaSala([Values("mao", "cor", "dono", "nulo", "ataque", "defensor")] string defeito)
        {
            var escalacao = Escalacao.Nova(3);
            var cores = escalacao.lugares.Select(l => l.cor).ToArray();
            var partida = Partida.Comecar(Regras, cores, new System.Random(1).Next);
            var (eu, estado) = (cores[0], partida.EstadoPara(cores[0]));
            var minha = estado.jogadores.First(j => j.cor == eu);
            if (defeito == "mao") minha.mao = Enumerable.Repeat(new EstadoDaPartida.CartaGuardada(), 9000).ToArray();
            else if (defeito == "cor") minha.cor = 1_000_000;
            else if (defeito == "dono") estado.casas[3].dono = 77;
            else if (defeito == "nulo") estado.casas = null;
            using var falsa = Linha.Escutar(null);
            falsa.Entrou += quem =>
            {
                falsa.Enviar(quem, Pacote.Fechar(Assunto.Comeco, new Comeco { escalacao = escalacao, estado = estado, cor = eu }));
                var (origem, alvo) = (Regras.Territorios[0], Regras.Territorios[1]);
                falsa.Enviar(quem, Pacote.Fechar(Assunto.Lance, new Lance
                {
                    autor = eu, jogada = Jogada.Atacar(origem, alvo, 1), depois = partida.EstadoPara(eu),
                    ataque = new AtaqueResolvido { Origem = origem, Alvo = alvo, Ataque = new[] { 6 }, Defesa = new[] { 1 }, Conquistou = true, Movidos = defeito == "defensor" ? 1 : 2_000_000, Defensor = defeito == "defensor" ? 99 : cores[1] },
                }));
            };
            var convidado = Chega("Beto");
            _ = convidado.Online.Entrar(falsa.Porta.ToString(), convidado.Lugar);
            Ate(() =>
            {
                falsa.Andar();
                return convidado.Motivo != null;
            }, "sair da sala");
            StringAssert.Contains("versão", convidado.Motivo);
            Assert.AreEqual(defeito is "ataque" or "defensor", convidado.Partida != null, "só o lance estava torto");
        }

        [Test]
        public void OQueOAnfitriaoEscreveChegaCurtoESemMarcas()
        {
            using var falsa = Linha.Escutar(null);
            var escalacao = Escalacao.Nova(2);
            escalacao.lugares[0].nome = "<b>Ana</b>";
            falsa.Entrou += quem =>
            {
                falsa.Enviar(quem, Pacote.Fechar(Assunto.Sala, new Sala { escalacao = escalacao, meu = 1 }));
                falsa.Enviar(quem, Pacote.Fechar(Assunto.Recusa, new Aviso { texto = new string('a', 20000) }));
            };
            var convidado = Chega("Beto");
            _ = convidado.Online.Entrar(falsa.Porta.ToString(), convidado.Lugar);
            Ate(() =>
            {
                falsa.Andar();
                return convidado.Motivo != null;
            }, "a recusa");
            Assert.AreEqual("bAna/b", convidado.Sala.escalacao.lugares[0].nome);
            Assert.Less(convidado.Motivo.Length, 300);
        }

        [Test]
        public void OArremessoTortoNaoServe()
        {
            var bom = JsonUtility.FromJson<PedidoDeArremesso>(JsonUtility.ToJson(Pessoa.Arremesso(4)));
            Assert.IsTrue(bom.Serve(4));
            Assert.IsFalse(bom.Serve(5));
            Assert.IsFalse(default(PedidoDeArremesso).Serve(4));
            var torto = Pessoa.Arremesso(4);
            torto.Dados[2].Velocidade.x = float.NaN;
            Assert.IsFalse(torto.Serve(4));
            torto = Pessoa.Arremesso(4);
            torto.Dados[0].Lugar.rotation = default;
            Assert.IsFalse(torto.Serve(4));
        }

        [Test]
        public void AJanelaDeEnvioCheiaNaoPerdeNada()
        {
            using var sala = Linha.Escutar(null);
            using var outra = Linha.Ligar(null, sala.Porta);
            var chegaram = new List<int>();
            sala.Entrou += quem =>
            {
                for (var i = 0; i < 500; i++) sala.Enviar(quem, BitConverter.GetBytes(i).Concat(new byte[i % 7 == 0 ? 6000 : 40]).ToArray());
            };
            outra.Chegou += (_, pacote) => chegaram.Add(BitConverter.ToInt32(pacote, 0));
            for (var prazo = Time.realtimeSinceStartup + 10f; chegaram.Count < 500 && Time.realtimeSinceStartup < prazo;)
            {
                sala.Andar();
                outra.Andar();
            }
            CollectionAssert.AreEqual(Enumerable.Range(0, 500), chegaram);
        }
    }
}
