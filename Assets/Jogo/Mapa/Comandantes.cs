using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Jogo.Mapa
{
    public enum Personagem { Topetao, Friovski, Binoculo, Jubao, Picanha, Bicornet, Condensado }

    public enum Boca { Neutra, Sorriso, Gargalhada, Dentes, Grito, Triste, Bico }

    /// <summary>Lugar e giro do acessório.</summary>
    public readonly struct Apoio
    {
        public readonly Vector3 Lugar, Giro;

        public Apoio(Vector3 lugar, Vector3 giro) => (Lugar, Giro) = (lugar, giro);
    }

    /// <summary>
    /// As peças de um comandante e onde cada uma se encaixa. A medida é a altura da cabeça, do queixo ao topo do crânio, que vale 1.
    /// O centro da cabeça é a origem e o rosto olha para -Z, o lado da câmera, como nas miniaturas do mapa.
    /// </summary>
    public sealed class Comandante
    {
        public string Nome;
        public Mesh Corpo, Cabeca, Cabelo, Acessorio;
        /// <summary>Peças do lado direito da tela. As do outro lado são as mesmas, espelhadas.</summary>
        public Mesh Sobrancelha;
        public Mesh Olho, Iris, Palpebra, Gota;
        /// <summary>Na ordem de <see cref="Boca"/>.</summary>
        public Mesh[] Bocas;
        public Vector3 LugarDoOlho, TamanhoDoOlho, LugarDaSobrancelha, LugarDaBoca;
        public float LarguraDaBoca;
        public Apoio Repouso, Uso, Erguido;
        /// <summary>Os óculos acompanham a cabeça; o que fica na mão ou no ombro acompanha o corpo.</summary>
        public bool AcessorioNaCabeca;
        /// <summary>Quanto o cabelo ou o chapéu balança atrasado em relação à cabeça.</summary>
        public float Balanco;
        /// <summary>O olhar de sempre: 0 é arregalado e 1 é fechado.</summary>
        public float PalpebraNoNeutro = 0.26f;
        /// <summary>Quanto o rosto se mexe em cada humor: 1 é o normal, menos que isso é cara de paisagem.</summary>
        public float Expressividade = 1f;

        public IEnumerable<Mesh> Malhas => new[] { Corpo, Cabeca, Cabelo, Acessorio, Sobrancelha, Olho, Iris, Palpebra, Gota }.Concat(Bocas);

        public void Destruir()
        {
            foreach (var malha in Malhas) Object.Destroy(malha);
        }
    }

    /// <summary>
    /// Comandantes de charge, cada um feito para ser reconhecido pela silhueta, pelo cabelo e pelo acessório.
    /// O alfa da cor do vértice diz o acabamento: 0 é pele, 0.5 é pano ou cabelo e 1 é polido.
    /// </summary>
    public static class Comandantes
    {
        static readonly Color Ouro = Polido(0.96f, 0.72f, 0.20f), Aco = Polido(0.62f, 0.66f, 0.72f), Preto = Pano(0.07f, 0.07f, 0.09f), Branco = Pano(0.96f, 0.95f, 0.91f);
        static readonly Color FundoDaBoca = Pano(0.30f, 0.05f, 0.07f), Dente = Polido(0.98f, 0.97f, 0.92f), Lingua = Pano(0.88f, 0.36f, 0.38f), Traco = Pano(0.34f, 0.12f, 0.11f);
        static readonly Vector3 Frente = Vector3.back;

        public static Comandante Criar(Personagem personagem) => personagem switch
        {
            Personagem.Topetao => Topetao(),
            Personagem.Friovski => Friovski(),
            Personagem.Binoculo => Binoculo(),
            Personagem.Jubao => Jubao(),
            Personagem.Picanha => Picanha(),
            Personagem.Bicornet => Bicornet(),
            _ => Condensado(),
        };

        static Comandante Topetao()
        {
            var pele = Pele(0.95f, 0.60f, 0.34f);
            Color louro = Pano(0.98f, 0.79f, 0.36f), louroEscuro = Pano(0.86f, 0.60f, 0.20f), azul = Pano(0.11f, 0.17f, 0.40f), vermelho = Pano(0.86f, 0.10f, 0.10f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, azul, pele);
            Camisa(corpo, Branco, azul);
            corpo.Bola(vermelho, new(0f, -0.71f, -0.36f), new(0.17f, 0.15f, 0.13f));
            corpo.Fita(vermelho, new(0f, -0.74f, -0.37f), new(0.01f, -1f, -0.50f), new(0f, -1.5f, -0.46f), 0.23f, 0.06f);
            Dragonas(corpo, Ouro, 1.15f);
            Medalhas(corpo, -0.55f, 1, 2);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.88f, 0.90f, 0.90f, new(0.15f, 0.20f, 0.17f));
            foreach (var lado in Lados)
            {
                // As olheiras claras de quem usou óculos na cama de bronzeamento.
                cabeca.Bola(Pele(1f, 0.80f, 0.62f), new(lado * 0.175f, 0.04f, -0.405f), new(0.33f, 0.33f, 0.14f));
                cabeca.Mecha(louroEscuro, new(lado * 0.43f, 0.30f, -0.12f), new(lado * 0.56f, 0.10f, 0.05f), new(lado * 0.44f, -0.14f, 0.24f), 0.34f, 0.16f);
            }

            var cabelo = new Molde();
            cabelo.Bola(louroEscuro, new(0f, 0.34f, 0.10f), new(0.98f, 0.52f, 0.98f));
            // O topete corre de um lado ao outro, em ondas empilhadas que avançam por cima da testa, e termina numa pontinha arrebitada.
            for (var i = 0; i < 5; i++)
                cabelo.Mecha(i % 2 == 0 ? louro : louroEscuro, new(0.58f - 0.03f * i, 0.20f + 0.07f * i, -0.24f + 0.12f * i), new(0.20f, 0.60f + 0.10f * i, -1.02f + 0.24f * i), new(-0.68f + 0.03f * i, 0.36f + 0.05f * i, -0.26f + 0.12f * i), 0.30f, 0.28f);
            cabelo.Mecha(louro, new(-0.36f, 0.42f, -0.44f), new(-0.78f, 0.30f, -0.40f), new(-0.72f, 0.68f, -0.30f), 0.20f, 0.18f);

            var acessorio = new Molde();
            Punho(acessorio, pele, azul);
            acessorio.Mecha(pele, new(-0.05f, 0.02f, -0.06f), new(-0.09f, 0.18f, -0.08f), new(-0.01f, 0.38f, -0.03f), 0.17f, 0.17f);
            acessorio.Caixa(Polido(1f, 0.92f, 0.76f), new(-0.02f, 0.29f, -0.115f), new(0.07f, 0.09f, 0.03f), 0.014f, Quaternion.Euler(6f, 0f, -8f));

            return new Comandante
            {
                Nome = "Tronald Dump",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = cabelo.Fechar("Cabelo"), Acessorio = acessorio.Fechar("Joinha"),
                Repouso = new(new(0.72f, -0.98f, -0.55f), new(0f, 0f, -10f)), Uso = new(new(0.62f, -0.56f, -0.62f), new(0f, 0f, 4f)), Erguido = new(new(0.70f, -0.30f, -0.55f), new(0f, 0f, -8f)),
                Balanco = 0.9f, PalpebraNoNeutro = 0.38f,
            }.ComRosto(pele, Polido(0.30f, 0.55f, 0.80f), louroEscuro, 0.075f, 0.85f);
        }

        static Comandante Friovski()
        {
            var pele = Pele(0.96f, 0.79f, 0.69f);
            Color verde = Pano(0.25f, 0.33f, 0.27f), pelo = Pano(0.47f, 0.37f, 0.30f), peloClaro = Pano(0.60f, 0.49f, 0.40f), couro = Pano(0.23f, 0.17f, 0.15f), vermelho = Pano(0.78f, 0.12f, 0.12f), cabeloRalo = Pano(0.72f, 0.60f, 0.42f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, verde, pele);
            foreach (var lado in Lados)
            {
                corpo.Fita(peloClaro, new(lado * 0.36f, -0.56f, 0.05f), new(lado * 0.36f, -0.76f, -0.42f), new(lado * 0.10f, -1.04f, -0.50f), 0.26f, 0.13f);
                corpo.Caixa(vermelho, new(lado * 0.27f, -0.83f, -0.505f), new(0.10f, 0.15f, 0.04f), 0.015f, Quaternion.Euler(10f, 0f, lado * -32f));
                corpo.Torno(Ouro, new(lado * 0.10f, -1.16f, -0.44f), Deitado, 14, 0f, 0f, 0.045f, 0f, 0.04f, 0.03f, 0f, 0.035f);
            }
            Dragonas(corpo, vermelho, 0.9f);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.80f, 0.72f, 0.98f, new(0.13f, 0.24f, 0.15f));
            foreach (var lado in Lados)
                cabeca.Mecha(cabeloRalo, new(lado * 0.36f, 0.36f, -0.26f), new(lado * 0.42f, 0.14f, -0.24f), new(lado * 0.39f, -0.06f, -0.20f), 0.15f, 0.07f);

            // Alto o bastante para a sobrancelha que sobe aparecer.
            var cabelo = new Molde(new Vector3(0f, 0.08f, 0f));
            cabelo.Caixa(couro, new(0f, 0.56f, 0.06f), new(0.86f, 0.46f, 0.88f), 0.20f);
            cabelo.Caixa(pelo, new(0f, 0.40f, 0.04f), new(1.02f, 0.24f, 1.02f), 0.115f);
            cabelo.Caixa(peloClaro, new(0f, 0.55f, -0.40f), new(0.66f, 0.36f, 0.16f), 0.078f, Quaternion.Euler(-8f, 0f, 0f));
            foreach (var lado in Lados)
            {
                // As abas soltas, abertas para os lados, dão a silhueta.
                cabelo.Mecha(pelo, new(lado * 0.44f, 0.50f, 0.04f), new(lado * 0.62f, 0.22f, 0.02f), new(lado * 0.74f, -0.16f, 0.02f), 0.46f, 0.24f);
                cabelo.Fita(couro, new(lado * 0.72f, -0.10f, 0.02f), new(lado * 0.78f, -0.24f, 0.02f), new(lado * 0.72f, -0.36f, 0.02f), 0.035f, 0.035f);
            }
            cabelo.Torno(Ouro, new(0f, 0.56f, -0.475f), Deitado, 24, 0f, 0f, 0.12f, 0f, 0.11f, 0.035f, 0.075f, 0.03f, 0f, 0.05f);
            cabelo.Bola(vermelho, new(0f, 0.56f, -0.52f), new(0.10f, 0.10f, 0.05f));

            // O ursinho no ombro sente tudo o que o dono não mostra.
            var urso = new Molde();
            Color marrom = Pano(0.55f, 0.33f, 0.17f), marromClaro = Pano(0.86f, 0.66f, 0.44f);
            urso.Bola(marrom, new(0f, -0.28f, 0.03f), new(0.38f, 0.42f, 0.34f));
            urso.Bola(marrom, new(0f, 0f, 0f), new(0.42f, 0.38f, 0.36f));
            urso.Bola(marromClaro, new(0f, -0.06f, -0.16f), new(0.20f, 0.16f, 0.14f));
            urso.Bola(Preto, new(0f, -0.02f, -0.23f), new(0.08f, 0.06f, 0.05f));
            foreach (var lado in Lados)
            {
                urso.Bola(marrom, new(lado * 0.16f, 0.16f, 0.01f), new(0.17f, 0.17f, 0.10f));
                urso.Bola(marromClaro, new(lado * 0.16f, 0.155f, -0.035f), new(0.10f, 0.10f, 0.05f));
                urso.Bola(Polido(0.05f, 0.04f, 0.05f), new(lado * 0.095f, 0.05f, -0.165f), new(0.065f, 0.075f, 0.05f));
                urso.Bola(marrom, new(lado * 0.19f, -0.24f, -0.10f), new(0.13f, 0.20f, 0.14f), Quaternion.Euler(-30f, 0f, lado * 30f));
            }

            return new Comandante
            {
                Nome = "Vladimir Rasputin",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = cabelo.Fechar("Chapéu de pelo"), Acessorio = urso.Fechar("Ursinho"),
                Repouso = new(new(0.74f, -0.46f, -0.28f), new(0f, 8f, -8f)), Uso = new(new(0.74f, -0.30f, -0.30f), new(0f, 40f, 6f)), Erguido = new(new(0.76f, -0.26f, -0.30f), new(0f, 6f, 8f)),
                Balanco = 0.25f, PalpebraNoNeutro = 0.43f, Expressividade = 0.7f,
            }.ComRosto(pele, Polido(0.42f, 0.62f, 0.74f), cabeloRalo, 0.055f, 0.75f);
        }

        static Comandante Binoculo()
        {
            var pele = Pele(0.97f, 0.79f, 0.60f);
            Color terno = Pano(0.20f, 0.22f, 0.27f), cabeloPreto = Pano(0.09f, 0.08f, 0.10f), raspado = Pano(0.42f, 0.33f, 0.28f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, terno, pele);
            corpo.Torno(terno, new(0f, -0.76f, 0.04f), Quaternion.identity, 32, 0.33f, 0f, 0.31f, 0.20f, 0.27f, 0.20f, 0.27f, 0.02f);
            corpo.Fita(Ouro, new(0f, -0.70f, -0.33f), new(0f, -0.96f, -0.50f), new(0f, -1.5f, -0.44f), 0.03f, 0.03f);
            Dragonas(corpo, Ouro, 0.95f);
            Medalhas(corpo, -0.42f, 3, 3);
            Medalhas(corpo, 0.42f, 3, 3);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.98f, 0.92f, 0.82f, new(0.15f, 0.14f, 0.13f));
            foreach (var lado in Lados)
                cabeca.Bola(raspado, new(lado * 0.345f, 0.24f, 0.02f), new(0.24f, 0.44f, 0.82f));

            // Um tijolo que abre para cima, com o corte reto na testa.
            var cabelo = new Molde();
            cabelo.Moldar(Formas.CaixaArredondada(Vector3.one, 0.22f, Divisoes), cabeloPreto, p =>
                new Vector3(p.x * Mathf.Lerp(0.70f, 1.04f, p.y + 0.5f), 0.56f + p.y * 0.56f + 0.07f * p.x, 0.02f + p.z * Mathf.Lerp(0.90f, 1.02f, p.y + 0.5f)));
            // Fios penteados para trás, um tom acima, para o bloco não virar gorro.
            for (var i = 0; i < 6; i++)
                cabelo.Mecha(Pano(0.15f, 0.14f, 0.18f), new(-0.27f + i * 0.108f, 0.31f, -0.41f), new(-0.32f + i * 0.128f, 0.62f, -0.55f), new(-0.40f + i * 0.17f, 0.79f + 0.012f * i, -0.30f), 0.17f, 0.10f);

            var binoculo = new Molde();
            Color corpoDoBinoculo = Pano(0.24f, 0.28f, 0.20f);
            foreach (var lado in Lados)
            {
                binoculo.Torno(corpoDoBinoculo, new(lado * 0.175f, 0f, 0.10f), Deitado, 24, 0f, 0f, 0.115f, 0f, 0.115f, 0.10f, 0.16f, 0.16f, 0.16f, 0.32f, 0.135f, 0.32f, 0.125f, 0.29f);
                binoculo.Torno(Ouro, new(lado * 0.175f, 0f, 0.10f), Deitado, 24, 0.162f, 0.27f, 0.172f, 0.28f, 0.172f, 0.31f, 0.162f, 0.32f);
                binoculo.Bola(Polido(0.35f, 0.62f, 0.85f), new(lado * 0.175f, 0f, -0.185f), new(0.26f, 0.26f, 0.05f));
                binoculo.Bola(Dente, new(lado * 0.175f - 0.05f, 0.05f, -0.205f), new(0.07f, 0.05f, 0.02f), Quaternion.Euler(0f, 0f, 35f));
                binoculo.Caixa(pele, new(lado * 0.36f, -0.05f, 0f), new(0.16f, 0.24f, 0.24f), 0.075f);
                // O braço faz a curva do cotovelo e termina no ombro quando o binóculo está no alto.
                binoculo.Fita(terno, new(lado * 0.38f, -0.10f, 0.02f), new(lado * 0.88f, -0.50f, 0.05f), new(lado * 0.66f, -1.25f, 0.66f), 0.25f, 0.25f);
            }
            binoculo.Caixa(corpoDoBinoculo, new(0f, 0.01f, 0f), new(0.16f, 0.10f, 0.16f), 0.03f);

            return new Comandante
            {
                Nome = "Kim Jong-Boom",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = cabelo.Fechar("Cabelo"), Acessorio = binoculo.Fechar("Binóculo"),
                Repouso = new(new(0f, -0.93f, -0.72f), new(-18f, 0f, 0f)), Uso = new(new(0f, 0.05f, -0.68f), Vector3.zero), Erguido = new(new(0f, 0.56f, -0.66f), new(8f, 0f, 7f)),
                Balanco = 0.35f,
            }.ComRosto(pele, Polido(0.20f, 0.12f, 0.08f), cabeloPreto, 0.065f, 1f);
        }

        static Comandante Jubao()
        {
            var pele = Pele(0.96f, 0.76f, 0.63f);
            Color castanho = Pano(0.36f, 0.21f, 0.12f), castanhoClaro = Pano(0.52f, 0.32f, 0.18f), couro = Polido(0.10f, 0.10f, 0.13f), celeste = Pano(0.45f, 0.72f, 0.94f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, couro, pele);
            Camisa(corpo, Pano(0.20f, 0.20f, 0.24f), couro);
            corpo.Fita(celeste, new(-0.62f, -0.70f, -0.30f), new(-0.10f, -0.98f, -0.60f), new(0.62f, -1.50f, -0.46f), 0.26f, 0.05f);
            corpo.Fita(Branco, new(-0.62f, -0.70f, -0.32f), new(-0.10f, -0.98f, -0.62f), new(0.62f, -1.50f, -0.48f), 0.09f, 0.05f);
            Dragonas(corpo, Aco, 0.95f);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.84f, 0.88f, 0.92f, new(0.15f, 0.21f, 0.17f));
            foreach (var lado in Lados)
            {
                cabeca.Mecha(castanho, new(lado * 0.40f, 0.26f, -0.26f), new(lado * 0.46f, -0.08f, -0.30f), new(lado * 0.33f, -0.34f, -0.36f), 0.19f, 0.12f);
                cabeca.Bola(Pele(0.84f, 0.60f, 0.52f), new(lado * 0.175f, -0.035f, -0.41f), new(0.29f, 0.24f, 0.12f));
            }

            var cabelo = new Molde();
            cabelo.Bola(castanho, new(0f, 0.30f, 0.14f), new(1.10f, 0.72f, 1.04f));
            // A juba nasce em leque: as mechas alternam comprimento e tom para nunca parecer penteada.
            const int mechas = 13;
            for (var i = 0; i < mechas; i++)
            {
                var angulo = Mathf.Lerp(-28f, 208f, i / (mechas - 1f)) * Mathf.Deg2Rad;
                var fora = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0f);
                var comprimento = 0.78f + 0.10f * (i % 3);
                cabelo.Mecha(i % 2 == 0 ? castanho : castanhoClaro, new Vector3(0f, 0.16f, 0.10f) + fora * 0.26f, new Vector3(0f, 0.24f, -0.06f) + fora * 0.66f, new Vector3(0.05f, 0.04f, 0.02f) + fora * comprimento, 0.32f, 0.30f);
            }
            for (var i = 0; i < 5; i++)
                cabelo.Mecha(i % 2 == 0 ? castanhoClaro : castanho, new(0.32f - i * 0.13f, 0.54f, 0f), new(0.36f - i * 0.17f, 0.66f, -0.48f), new(0.46f - i * 0.23f, 0.29f + 0.03f * (i % 2), -0.52f), 0.28f, 0.16f);

            var serra = new Molde();
            var amarelo = Polido(0.98f, 0.70f, 0.08f);
            Punho(serra, pele, couro);
            serra.Caixa(amarelo, new(0f, 0.15f, -0.02f), new(0.36f, 0.25f, 0.26f), 0.07f);
            serra.Caixa(Preto, new(0f, 0.15f, -0.145f), new(0.20f, 0.10f, 0.03f), 0.014f);
            serra.Fita(Preto, new(-0.17f, 0.08f, -0.08f), new(-0.34f, 0.12f, -0.12f), new(-0.15f, 0.27f, -0.08f), 0.05f, 0.05f);
            serra.Caixa(Aco, new(0f, 0.58f, -0.02f), new(0.18f, 0.72f, 0.05f), 0.024f);
            serra.Torno(Aco, new(0f, 0.93f, 0.005f), Deitado, 24, 0f, 0f, 0.09f, 0f, 0.09f, 0.05f, 0f, 0.05f);
            // Dentes redondos: é de brinquedo.
            foreach (var lado in Lados)
                for (var i = 0; i < 6; i++) serra.Bola(Preto, new(lado * 0.095f, 0.35f + i * 0.115f, -0.02f), new(0.07f, 0.075f, 0.06f));
            serra.Bola(Preto, new(0f, 1.025f, -0.02f), new(0.075f, 0.07f, 0.06f));

            return new Comandante
            {
                Nome = "Javier Mileão",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = cabelo.Fechar("Juba"), Acessorio = serra.Fechar("Motosserra de brinquedo"),
                Repouso = new(new(0.63f, -1.06f, -0.55f), new(0f, 0f, -8f)), Uso = new(new(0.62f, -0.86f, -0.60f), new(0f, 0f, -4f)), Erguido = new(new(0.68f, -0.52f, -0.50f), new(0f, 0f, 6f)),
                Balanco = 1.2f, PalpebraNoNeutro = 0.10f, Expressividade = 1.15f,
            }.ComRosto(pele, Polido(0.36f, 0.66f, 0.78f), castanho, 0.085f, 1f);
        }

        static Comandante Picanha()
        {
            var pele = Pele(0.88f, 0.61f, 0.46f);
            Color grisalho = Pano(0.90f, 0.89f, 0.86f), cinza = Pano(0.70f, 0.69f, 0.68f), oliva = Pano(0.40f, 0.46f, 0.24f), olivaEscuro = Pano(0.27f, 0.33f, 0.17f), vermelho = Pano(0.82f, 0.13f, 0.11f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, Branco, pele);
            for (var i = 0; i < 5; i++) Listra(corpo, Preto, 0.44f - i * 0.21f, 0.105f);
            corpo.Torno(vermelho, new(0f, -0.74f, 0.02f), Quaternion.Euler(-6f, 0f, 0f), 32, 0.30f, 0f, 0.40f, 0.03f, 0.41f, 0.11f, 0.33f, 0.18f, 0.24f, 0.17f);
            corpo.Mecha(vermelho, new(0.10f, -0.66f, -0.36f), new(0.16f, -0.84f, -0.56f), new(0.26f, -1.10f, -0.50f), 0.24f, 0.10f);
            corpo.Bola(vermelho, new(0.09f, -0.69f, -0.40f), new(0.17f, 0.15f, 0.12f));
            Dragonas(corpo, Ouro, 0.85f);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.92f, 0.94f, 0.90f, new(0.20f, 0.22f, 0.20f));
            // A barba veste o queixo por fora e abre espaço para a boca.
            cabeca.Moldar(Formas.CaixaArredondada(Vector3.one, 0.42f, Divisoes), grisalho, p =>
                new Vector3(p.x * Mathf.Lerp(0.84f, 1.02f, p.y + 0.5f), -0.33f + p.y * 0.52f + 0.55f * p.x * p.x, -0.02f + p.z * 0.98f));
            foreach (var lado in Lados)
            {
                cabeca.Mecha(grisalho, new(lado * 0.01f, -0.155f, -0.55f), new(lado * 0.14f, -0.15f, -0.58f), new(lado * 0.27f, -0.27f, -0.47f), 0.12f, 0.10f);
                cabeca.Mecha(cinza, new(lado * 0.42f, 0.34f, -0.10f), new(lado * 0.52f, 0.12f, 0f), new(lado * 0.46f, -0.12f, 0.06f), 0.30f, 0.16f);
            }

            var boina = new Molde();
            boina.Caixa(olivaEscuro, new(0f, 0.36f, 0.02f), new(0.92f, 0.13f, 0.94f), 0.06f);
            boina.Bola(oliva, new(-0.10f, 0.50f, 0.04f), new(1.26f, 0.36f, 1.16f), Quaternion.Euler(0f, 0f, 13f));
            boina.Bola(olivaEscuro, new(-0.14f, 0.69f, 0.04f), new(0.08f, 0.10f, 0.08f));
            boina.Torno(Ouro, new(0.24f, 0.44f, -0.47f), Deitado, 20, 0f, 0f, 0.095f, 0f, 0.085f, 0.035f, 0.05f, 0.03f, 0f, 0.05f);

            var espeto = new Molde();
            Color carne = Pano(0.52f, 0.20f, 0.12f), gordura = Pano(0.98f, 0.86f, 0.62f);
            Punho(espeto, pele, Branco);
            for (var i = 0; i < 5; i++) espeto.Caixa(Preto, new(0.01f, -0.36f - i * 0.21f, 0.03f), new(0.35f, 0.105f, 0.33f), 0.05f);
            espeto.Torno(Aco, Vector3.zero, Quaternion.identity, 12, 0f, -0.2f, 0.022f, -0.2f, 0.022f, 0.98f, 0f, 1.08f);
            for (var i = 0; i < 3; i++)
            {
                var giro = Quaternion.Euler(0f, i * 25f - 20f, i % 2 == 0 ? 7f : -7f);
                var lugar = new Vector3(0f, 0.32f + i * 0.235f, 0f);
                espeto.Caixa(carne, lugar, new(0.34f, 0.20f, 0.24f), 0.08f, giro);
                espeto.Caixa(gordura, lugar + giro * new Vector3(0f, 0.075f, 0f), new(0.35f, 0.075f, 0.25f), 0.035f, giro);
            }

            return new Comandante
            {
                Nome = "Ladrão Inácio",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = boina.Fechar("Boina"), Acessorio = espeto.Fechar("Espeto"),
                Repouso = new(new(0.66f, -1.08f, -0.52f), new(0f, 0f, -6f)), Uso = new(new(0.52f, -0.98f, -0.80f), new(0f, 0f, 12f)), Erguido = new(new(0.70f, -0.58f, -0.50f), new(0f, 0f, 2f)),
                Balanco = 0.35f,
            }.ComRosto(pele, Polido(0.24f, 0.14f, 0.09f), cinza, 0.085f, 0.85f, 0.045f);
        }

        static Comandante Bicornet()
        {
            var pele = Pele(0.97f, 0.78f, 0.67f);
            Color marinho = Pano(0.10f, 0.14f, 0.32f), castanho = Pano(0.42f, 0.28f, 0.18f), vermelho = Pano(0.84f, 0.12f, 0.14f), azul = Pano(0.14f, 0.32f, 0.80f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, marinho, pele);
            foreach (var lado in Lados)
            {
                corpo.Fita(Ouro, new(lado * 0.30f, -0.50f, 0.02f), new(lado * 0.36f, -0.66f, -0.36f), new(lado * 0.13f, -0.86f, -0.46f), 0.24f, 0.07f);
                corpo.Fita(marinho, new(lado * 0.31f, -0.52f, 0.02f), new(lado * 0.37f, -0.68f, -0.38f), new(lado * 0.15f, -0.87f, -0.48f), 0.17f, 0.07f);
                for (var i = 0; i < 3; i++)
                    corpo.Fita(Ouro, new(lado * 0.07f, -1.0f - i * 0.12f, -0.47f), new(lado * 0.20f, -0.97f - i * 0.12f, -0.52f), new(lado * 0.33f, -1.0f - i * 0.12f, -0.45f), 0.045f, 0.04f);
            }
            corpo.Bola(Branco, new(0f, -0.72f, -0.36f), new(0.24f, 0.18f, 0.18f));
            corpo.Mecha(Branco, new(0f, -0.70f, -0.38f), new(0f, -0.86f, -0.58f), new(0f, -1.02f, -0.48f), 0.26f, 0.12f);
            Dragonas(corpo, Ouro, 1.1f);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.77f, 0.68f, 0.94f, new(0.12f, 0.25f, 0.19f));
            foreach (var lado in Lados)
                cabeca.Mecha(castanho, new(lado * 0.34f, 0.36f, -0.28f), new(lado * 0.41f, 0.06f, -0.28f), new(lado * 0.36f, -0.20f, -0.26f), 0.17f, 0.08f);

            // Bicorne de lado, com as duas pontas para fora: é a silhueta mais larga de todas.
            var chapeu = new Molde();
            chapeu.Bola(marinho, new(0f, 0.42f, 0.06f), new(0.90f, 0.56f, 0.92f));
            Aba(Ouro, 1.06f, -0.20f, 0f);
            Aba(marinho, 1f, -0.225f, 0.005f);
            foreach (var (cor, tamanho, frente) in new[] { (vermelho, 0.25f, 0f), (Branco, 0.17f, 0.02f), (azul, 0.09f, 0.04f) })
                chapeu.Torno(cor, new(0.26f, 0.56f, -0.315f - frente), Deitado, 24, 0f, 0f, tamanho / 2f, 0f, tamanho / 2f, 0.02f, 0f, 0.03f);

            void Aba(Color cor, float escala, float z, float sobe) => chapeu.Moldar(Formas.CaixaArredondada(Vector3.one, 0.45f, Divisoes), cor, p =>
                new Vector3(p.x * 1.62f * escala, 0.55f + sobe + p.y * escala * Mathf.Lerp(0.66f, 0.16f, Mathf.Pow(Mathf.Abs(p.x) * 2f, 1.5f)) - 0.55f * p.x * p.x, z + p.z * 0.16f + 0.45f * p.x * p.x));

            var oculos = new Molde();
            foreach (var lado in Lados)
            {
                oculos.Moldar(Formas.CaixaArredondada(Vector3.one, 0.5f, Divisoes), Ouro, p => Lente(p, lado, 0.36f, 0f));
                oculos.Moldar(Formas.CaixaArredondada(Vector3.one, 0.5f, Divisoes), Polido(0.12f, 0.36f, 0.74f), p => Lente(p, lado, 0.31f, -0.02f));
                oculos.Mecha(Polido(0.75f, 0.90f, 1f), new(lado * 0.18f - 0.09f, -0.02f, -0.045f), new(lado * 0.18f - 0.05f, 0.07f, -0.05f), new(lado * 0.18f + 0.04f, 0.10f, -0.045f), 0.05f, 0.02f);
                oculos.Fita(Ouro, new(lado * 0.33f, 0.07f, 0f), new(lado * 0.44f, 0.07f, 0.02f), new(lado * 0.44f, 0.05f, 0.40f), 0.035f, 0.035f);
            }
            oculos.Fita(Ouro, new(-0.08f, 0.06f, -0.01f), new(0f, 0.10f, -0.03f), new(0.08f, 0.06f, -0.01f), 0.035f, 0.035f);

            // Gota deitada: mais larga em cima e puxada para fora embaixo, como nos óculos de aviador.
            static Vector3 Lente(Vector3 p, float lado, float tamanho, float z) =>
                new(lado * (0.185f + p.x * tamanho * (0.92f + 0.35f * p.y) - 0.10f * tamanho * p.y), p.y * tamanho * 0.88f, z + p.z * 0.05f);

            return new Comandante
            {
                Nome = "Emmanuel Macarron",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = chapeu.Fechar("Bicorne"), Acessorio = oculos.Fechar("Óculos"),
                Repouso = new(new(0f, 0.33f, -0.58f), new(12f, 0f, 0f)), Uso = new(new(0f, 0.03f, -0.60f), Vector3.zero), Erguido = new(new(0f, 0.03f, -0.60f), new(0f, 0f, 5f)),
                AcessorioNaCabeca = true, Balanco = 0.3f,
            }.ComRosto(pele, Polido(0.30f, 0.52f, 0.72f), castanho, 0.06f, 0.85f);
        }

        static Comandante Condensado()
        {
            var pele = Pele(0.95f, 0.73f, 0.60f);
            Color farda = Pano(0.30f, 0.36f, 0.22f), manchaEscura = Pano(0.17f, 0.21f, 0.13f), manchaClara = Pano(0.52f, 0.49f, 0.31f), verde = Pano(0.05f, 0.52f, 0.22f), amarelo = Pano(0.99f, 0.82f, 0.10f);
            Color cabeloEscuro = Pano(0.17f, 0.14f, 0.13f), cabeloClaro = Pano(0.30f, 0.26f, 0.24f), grisalho = Pano(0.55f, 0.53f, 0.51f);

            var corpo = new Molde(PescocoCurto);
            Tronco(corpo, farda, pele);
            // Camuflagem em manchas grandes: as pequenas somem no retrato.
            foreach (var (cor, lugar, tamanho) in new[]
            {
                (manchaEscura, new Vector3(-0.56f, -1.16f, -0.33f), new Vector3(0.36f, 0.20f, 0.14f)), (manchaClara, new(-0.30f, -1.36f, -0.36f), new(0.34f, 0.16f, 0.12f)),
                (manchaEscura, new(0.60f, -0.98f, -0.29f), new(0.30f, 0.22f, 0.14f)), (manchaClara, new(0.36f, -0.88f, -0.34f), new(0.26f, 0.14f, 0.12f)),
            }) corpo.Bola(cor, lugar, tamanho, Quaternion.Euler(0f, 0f, 18f));
            foreach (var lado in Lados)
                corpo.Fita(manchaEscura, new(lado * 0.30f, -0.54f, 0.02f), new(lado * 0.36f, -0.68f, -0.38f), new(lado * 0.08f, -0.88f, -0.46f), 0.22f, 0.08f);
            corpo.Fita(verde, new(0.62f, -0.70f, -0.30f), new(0.10f, -0.98f, -0.60f), new(-0.62f, -1.50f, -0.46f), 0.30f, 0.05f);
            corpo.Fita(amarelo, new(0.62f, -0.70f, -0.32f), new(0.10f, -0.98f, -0.62f), new(-0.62f, -1.50f, -0.48f), 0.13f, 0.05f);
            Dragonas(corpo, amarelo, 0.95f);

            var cabeca = new Molde();
            Rosto(cabeca, pele, 0.82f, 0.80f, 0.94f, new(0.15f, 0.25f, 0.18f));
            foreach (var lado in Lados)
                cabeca.Mecha(grisalho, new(lado * 0.38f, 0.36f, -0.22f), new(lado * 0.44f, 0.12f, -0.20f), new(lado * 0.38f, -0.10f, -0.14f), 0.20f, 0.10f);
            // As rugas da testa sempre franzida.
            foreach (var y in new[] { 0.345f, 0.40f })
                cabeca.Fita(Pele(0.80f, 0.54f, 0.43f), new(-0.12f, y, -0.435f), new(0.02f, y + 0.025f, -0.465f), new(0.16f, y, -0.43f), 0.018f, 0.02f);

            var cabelo = new Molde();
            cabelo.Bola(cabeloEscuro, new(0f, 0.31f, 0.12f), new(0.90f, 0.50f, 0.94f));
            // Risca de um lado: as mechas saem dela e escorrem para o outro, e as da frente caem na testa.
            for (var i = 0; i < 6; i++)
            {
                var z = -0.36f + 0.13f * i;
                cabelo.Mecha(i % 2 == 0 ? cabeloClaro : cabeloEscuro, new(0.24f, 0.52f, z + 0.04f), new(-0.22f, 0.76f - 0.02f * i, z - 0.05f), new(-0.47f, 0.20f, z + 0.05f), 0.21f, 0.15f);
                cabelo.Mecha(i % 2 == 0 ? cabeloEscuro : cabeloClaro, new(0.16f, 0.53f, z + 0.04f), new(0.42f, 0.60f, z), new(0.46f, 0.20f, z + 0.08f), 0.20f, 0.13f);
            }
            for (var i = 0; i < 4; i++)
                cabelo.Mecha(i % 2 == 0 ? cabeloEscuro : cabeloClaro, new(0.20f - 0.09f * i, 0.55f, -0.34f), new(0.10f - 0.13f * i, 0.58f, -0.62f), new(-0.05f - 0.12f * i, 0.36f - 0.035f * i, -0.50f + 0.03f * i), 0.17f, 0.10f);

            var lata = new Molde();
            Color creme = Polido(1f, 0.93f, 0.74f), azul = Pano(0.13f, 0.30f, 0.66f);
            Punho(lata, pele, farda);
            lata.Torno(Aco, new(0f, 0.02f, -0.03f), Quaternion.identity, 28, 0f, 0f, 0.185f, 0f, 0.195f, 0.02f, 0.18f, 0.04f, 0.18f, 0.44f, 0.195f, 0.46f, 0.185f, 0.48f, 0.165f, 0.48f, 0.165f, 0.45f, 0f, 0.45f);
            lata.Torno(Branco, new(0f, 0.02f, -0.03f), Quaternion.identity, 28, 0.18f, 0.07f, 0.188f, 0.075f, 0.188f, 0.405f, 0.18f, 0.41f);
            lata.Torno(azul, new(0f, 0.02f, -0.03f), Quaternion.identity, 28, 0.186f, 0.08f, 0.193f, 0.085f, 0.193f, 0.16f, 0.186f, 0.165f);
            lata.Bola(amarelo, new(0f, 0.31f, -0.215f), new(0.15f, 0.12f, 0.03f));
            // O leite transborda e escorre pela frente.
            lata.Bola(creme, new(0f, 0.49f, -0.03f), new(0.34f, 0.09f, 0.34f));
            lata.Mecha(creme, new(-0.06f, 0.51f, -0.17f), new(-0.08f, 0.44f, -0.27f), new(-0.08f, 0.24f, -0.225f), 0.085f, 0.06f);
            lata.Mecha(creme, new(0.07f, 0.51f, -0.16f), new(0.09f, 0.46f, -0.26f), new(0.09f, 0.35f, -0.215f), 0.07f, 0.05f);

            return new Comandante
            {
                Nome = "Capitão Bolsonabo",
                Corpo = corpo.Fechar("Corpo"), Cabeca = cabeca.Fechar("Cabeça"), Cabelo = cabelo.Fechar("Cabelo"), Acessorio = lata.Fechar("Leite condensado"),
                Repouso = new(new(0.68f, -1.02f, -0.55f), new(0f, 0f, -6f)), Uso = new(new(0.46f, -0.60f, -0.82f), new(0f, 0f, 38f)), Erguido = new(new(0.70f, -0.48f, -0.52f), new(0f, 0f, 4f)),
                Balanco = 0.7f, PalpebraNoNeutro = 0.30f,
            }.ComRosto(pele, Polido(0.34f, 0.52f, 0.68f), cabeloEscuro, 0.075f, 0.9f);
        }

        /// <summary>Olhos, pálpebras, sobrancelhas e bocas: mesma construção para todos, com as cores e medidas de cada um.</summary>
        static Comandante ComRosto(this Comandante comandante, Color pele, Color iris, Color sobrancelha, float grossura, float larguraDaBoca, float frenteDaBoca = 0f)
        {
            var olho = new Molde();
            olho.Bola(Polido(0.98f, 0.98f, 0.96f), Vector3.zero, Vector3.one);
            comandante.Olho = olho.Fechar("Olho");

            var menina = new Molde();
            menina.Bola(iris, new(0f, 0f, -0.44f), new(0.54f, 0.50f, 0.14f));
            menina.Bola(Polido(0.03f, 0.03f, 0.04f), new(0f, 0f, -0.48f), new(0.32f, 0.30f, 0.08f));
            menina.Bola(Polido(1f, 1f, 1f), new(-0.10f, 0.11f, -0.50f), new(0.14f, 0.13f, 0.06f));
            comandante.Iris = menina.Fechar("Íris");

            // Meia casca um pouco maior que o olho: girar em volta do eixo X abre e fecha.
            var palpebra = new Molde();
            palpebra.Moldar(Formas.CaixaArredondada(Vector3.one, 0.5f, Divisoes), new Color(pele.r * 0.90f, pele.g * 0.84f, pele.b * 0.82f, 0f), p => new Vector3(p.x, Mathf.Max(p.y, 0f), p.z) * 1.16f);
            // A linha dos cílios: sem ela o olho fechado vira só uma bola cor de pele.
            palpebra.Bola(Traco, Vector3.zero, new(1.19f, 0.13f, 1.19f));
            comandante.Palpebra = palpebra.Fechar("Pálpebra");

            var pelos = new Molde();
            pelos.Fita(sobrancelha, new(-0.13f, -0.01f, 0f), new(0.02f, 0.05f, -0.03f), new(0.14f, -0.015f, 0.05f), grossura, 0.07f);
            comandante.Sobrancelha = pelos.Fechar("Sobrancelha");

            var gota = new Molde();
            gota.Moldar(Formas.CaixaArredondada(Vector3.one, 0.5f, Divisoes), Polido(0.55f, 0.84f, 1f), p =>
                new Vector3(p.x * Mathf.Lerp(1.15f, 0.15f, p.y + 0.5f) * 0.12f, p.y * 0.18f, p.z * Mathf.Lerp(1.15f, 0.15f, p.y + 0.5f) * 0.12f));
            comandante.Gota = gota.Fechar("Gota");

            comandante.Bocas = new Mesh[Enum.GetValues(typeof(Boca)).Length];
            for (var i = 0; i < comandante.Bocas.Length; i++) comandante.Bocas[i] = FormaDaBoca((Boca)i);

            comandante.LugarDoOlho = new(0.175f, 0.06f, -0.41f);
            comandante.TamanhoDoOlho = new(0.25f, 0.27f, 0.20f);
            comandante.LugarDaSobrancelha = new(0.185f, 0.25f, -0.50f);
            comandante.LugarDaBoca = new(0f, -0.28f, -0.465f - frenteDaBoca);
            comandante.LarguraDaBoca = larguraDaBoca;
            return comandante;
        }

        static Mesh FormaDaBoca(Boca forma)
        {
            var m = new Molde();
            switch (forma)
            {
                case Boca.Neutra:
                    m.Fita(Traco, new(-0.15f, 0.005f, 0.02f), new(0f, -0.015f, -0.02f), new(0.15f, 0.005f, 0.02f), 0.042f, 0.04f);
                    break;
                case Boca.Sorriso:
                    m.Fita(Traco, new(-0.19f, 0.06f, 0.03f), new(0f, -0.13f, -0.03f), new(0.19f, 0.06f, 0.03f), 0.052f, 0.05f);
                    break;
                case Boca.Gargalhada:
                    // Reta em cima e redonda embaixo.
                    m.Moldar(Formas.CaixaArredondada(Vector3.one, 0.5f, Divisoes), FundoDaBoca, p => new Vector3(p.x * 0.44f, p.y > 0f ? 0.06f + p.y * 0.08f : 0.06f + p.y * 0.48f, p.z * 0.06f));
                    m.Caixa(Dente, new(0f, 0.045f, -0.025f), new(0.35f, 0.07f, 0.04f), 0.018f);
                    m.Bola(Lingua, new(0f, -0.105f, -0.015f), new(0.22f, 0.11f, 0.06f));
                    break;
                case Boca.Dentes:
                    m.Caixa(FundoDaBoca, Vector3.zero, new(0.40f, 0.19f, 0.05f), 0.024f);
                    foreach (var y in new[] { -0.04f, 0.04f })
                        for (var i = 0; i < 4; i++) m.Caixa(Dente, new(-0.129f + i * 0.086f, y, -0.02f), new(0.075f, 0.068f, 0.04f), 0.016f);
                    break;
                case Boca.Grito:
                    m.Bola(FundoDaBoca, new(0f, -0.02f, 0f), new(0.25f, 0.30f, 0.06f));
                    m.Caixa(Dente, new(0f, 0.085f, -0.02f), new(0.14f, 0.05f, 0.04f), 0.018f);
                    m.Bola(Lingua, new(0f, -0.11f, -0.015f), new(0.15f, 0.09f, 0.05f));
                    break;
                case Boca.Triste:
                    m.Fita(Traco, new(-0.17f, -0.07f, 0.03f), new(0f, 0.09f, -0.03f), new(0.17f, -0.07f, 0.03f), 0.050f, 0.05f);
                    m.Bola(Lingua, new(0f, -0.07f, 0f), new(0.15f, 0.05f, 0.06f));
                    break;
                default:
                    m.Bola(Lingua, new(0f, 0.025f, -0.02f), new(0.17f, 0.075f, 0.12f));
                    m.Bola(Lingua, new(0f, -0.035f, -0.02f), new(0.15f, 0.075f, 0.11f));
                    m.Bola(FundoDaBoca, new(0f, -0.004f, -0.065f), new(0.09f, 0.03f, 0.05f));
                    break;
            }
            return m.Fechar(forma.ToString());
        }

        /// <summary>Crânio, orelhas e nariz. Queixo e testa são frações da largura nas bochechas.</summary>
        static void Rosto(Molde m, Color pele, float largura, float queixo, float testa, Vector3 nariz)
        {
            m.Moldar(Formas.CaixaArredondada(Vector3.one, 0.38f, Divisoes), pele, p =>
            {
                var abertura = p.y < -0.05f ? Mathf.SmoothStep(queixo, 1f, (p.y + 0.5f) / 0.45f) : Mathf.SmoothStep(1f, testa, (p.y + 0.05f) / 0.55f);
                return new Vector3(p.x * largura * abertura, p.y, p.z * 0.92f);
            });
            foreach (var lado in Lados)
            {
                m.Bola(pele, new(lado * largura * 0.50f, -0.02f, 0.04f), new(0.14f, 0.25f, 0.18f), Quaternion.Euler(0f, lado * -20f, 0f));
                m.Bola(new Color(pele.r, pele.g * 0.84f, pele.b * 0.82f, 0f), new(lado * largura * 0.31f, -0.16f, -0.405f), new(0.25f, 0.17f, 0.10f));
            }
            m.Bola(new Color(pele.r * 0.98f, pele.g * 0.90f, pele.b * 0.88f, 0f), new(0f, -0.075f, -0.44f - nariz.z * 0.35f), nariz);
        }

        static void Tronco(Molde m, Color farda, Color pele)
        {
            m.Torno(new Color(pele.r * 0.80f, pele.g * 0.70f, pele.b * 0.68f, 0f), new(0f, -0.90f, 0.04f), Quaternion.identity, 28, 0.27f, 0f, 0.23f, 0.24f, 0.23f, 0.55f);
            m.Moldar(Formas.CaixaArredondada(new Vector3(1.66f, 1.10f, 0.86f), 0.36f, Divisoes), farda, p => new Vector3(p.x, p.y - 1.21f - 0.20f * p.x * p.x, p.z + 0.06f));
        }

        /// <summary>Faixa que abraça o tronco, um pouco por fora dele. A altura é medida do meio do tronco.</summary>
        static void Listra(Molde m, Color cor, float altura, float largura)
        {
            // Mesmas medidas da caixa do Tronco: cantos de 0.36 em volta de um miolo de 0.47 por 0.19 por 0.07.
            var perfil = new Vector2[] { new(1f, -0.5f), new(1f, -0.25f), new(1f, 0f), new(1f, 0.25f), new(1f, 0.5f) };
            // Meio passo de giro: nenhum vértice cai em cima do eixo, onde o sinal muda.
            var giro = Quaternion.Euler(0f, 180f / 48, 0f);
            m.Moldar(Formas.Tornear(perfil, 48), cor, ponto =>
            {
                var p = giro * ponto;
                var y = altura + p.y * largura;
                var sobra = Mathf.Max(Mathf.Abs(y) - 0.19f, 0f);
                var raio = Mathf.Sqrt(0.372f * 0.372f - sobra * sobra) * new Vector2(p.x, p.z).magnitude;
                // Boa parte da volta vai para o peito, que é curvo para baixo: com poucos pontos ali a faixa afundava na roupa.
                var volta = Mathf.Atan2(p.x, Mathf.Abs(p.z)) * Mathf.Rad2Deg;
                var canto = Mathf.Max(Mathf.Abs(volta) - 45f, 0f) * 2f * Mathf.Deg2Rad;
                var x = Mathf.Clamp(volta / 45f, -1f, 1f) * 0.47f + Mathf.Sign(p.x) * Mathf.Sin(canto) * raio;
                return new Vector3(x, y - 1.21f - 0.20f * x * x, Mathf.Sign(p.z) * (0.07f + Mathf.Cos(canto) * raio) + 0.06f);
            });
        }

        static void Camisa(Molde m, Color camisa, Color paleto)
        {
            var lapela = new Color(paleto.r * 1.5f, paleto.g * 1.5f, paleto.b * 1.5f, paleto.a);
            m.Mecha(camisa, new(0f, -0.56f, -0.26f), new(0f, -0.84f, -0.46f), new(0f, -1.46f, -0.38f), 0.56f, 0.08f);
            foreach (var lado in Lados)
            {
                m.Mecha(camisa, new(lado * 0.25f, -0.58f, -0.10f), new(lado * 0.27f, -0.66f, -0.44f), new(lado * 0.09f, -0.82f, -0.46f), 0.17f, 0.07f);
                m.Mecha(lapela, new(lado * 0.36f, -0.60f, -0.06f), new(lado * 0.44f, -0.86f, -0.56f), new(lado * 0.08f, -1.40f, -0.48f), 0.27f, 0.08f);
            }
        }

        /// <summary>Exageradas de propósito: são o que diz "militar" quando o retrato fica pequeno.</summary>
        static void Dragonas(Molde m, Color cor, float tamanho)
        {
            foreach (var lado in Lados)
            {
                var centro = new Vector3(lado * 0.68f, -0.745f, 0f);
                var giro = Quaternion.Euler(0f, 0f, lado * -16f);
                m.Bola(cor, centro, new Vector3(0.46f, 0.13f, 0.50f) * tamanho, giro);
                m.Torno(Ouro, centro + giro * Vector3.up * (0.05f * tamanho), giro, 20, 0.12f * tamanho, 0f, 0.13f * tamanho, 0.03f, 0.08f * tamanho, 0.04f, 0f, 0.035f);
                for (var i = 0; i < 9; i++)
                {
                    var angulo = (i / 8f * 200f - 100f) * Mathf.Deg2Rad;
                    var fora = giro * new Vector3(lado * Mathf.Cos(angulo) * 0.215f, 0f, Mathf.Sin(angulo) * 0.235f) * tamanho;
                    m.Bola(Ouro, centro + fora + Vector3.down * (0.08f * tamanho), new Vector3(0.065f, 0.17f, 0.065f) * tamanho);
                }
            }
        }

        static void Medalhas(Molde m, float x, int colunas, int linhas)
        {
            Color[] fitas = { Pano(0.85f, 0.15f, 0.15f), Pano(0.20f, 0.45f, 0.85f), Pano(0.20f, 0.62f, 0.32f) };
            for (var linha = 0; linha < linhas; linha++)
                for (var coluna = 0; coluna < colunas; coluna++)
                {
                    var lugar = new Vector3(x + (coluna - (colunas - 1) / 2f) * 0.135f, -0.90f - linha * 0.16f, -0.405f - 0.02f * linha);
                    m.Caixa(fitas[(coluna + linha) % fitas.Length], lugar, new(0.09f, 0.09f, 0.04f), 0.012f);
                    m.Torno(Ouro, lugar + new Vector3(0f, -0.07f, -0.005f), Deitado, 14, 0f, 0f, 0.056f, 0f, 0.05f, 0.03f, 0f, 0.035f);
                }
        }

        /// <summary>Mão fechada com punho de camisa e manga, segurando o que passar pela origem na vertical.</summary>
        static void Punho(Molde m, Color pele, Color manga)
        {
            m.Caixa(pele, new(0f, -0.03f, 0f), new(0.27f, 0.25f, 0.23f), 0.09f);
            for (var i = 0; i < 4; i++) m.Bola(pele, new(-0.01f, 0.06f - i * 0.062f, -0.105f), new(0.25f, 0.074f, 0.10f));
            m.Caixa(Branco, new(0f, -0.19f, 0.01f), new(0.25f, 0.09f, 0.23f), 0.04f);
            // Comprida para o corte da manga ficar sempre fora do quadro, mesmo com a mão no alto.
            m.Caixa(manga, new(0.01f, -0.81f, 0.03f), new(0.33f, 1.20f, 0.31f), 0.10f);
        }

        const int Divisoes = 10;
        /// <summary>Sobe o tronco inteiro contra o queixo: cabeça grande e quase sem pescoço é o que faz a charge.</summary>
        static readonly Vector3 PescocoCurto = new(0f, 0.15f, 0f);
        static readonly float[] Lados = { -1f, 1f };
        /// <summary>Leva o eixo do torneado para a frente do rosto.</summary>
        static readonly Quaternion Deitado = Quaternion.Euler(-90f, 0f, 0f);

        static Color Pele(float r, float g, float b) => new(r, g, b, 0f);
        static Color Pano(float r, float g, float b) => new(r, g, b, 0.5f);
        static Color Polido(float r, float g, float b) => new(r, g, b, 1f);

        /// <summary>Junta as formas numa malha só, deformando cada uma no caminho.</summary>
        sealed class Molde
        {
            const float Passo = 0.004f;

            readonly Vector3 origem;
            readonly List<Vector3> vertices = new(), normais = new();
            readonly List<Color> cores = new();
            readonly List<int> triangulos = new();

            public Molde(Vector3 origem = default) => this.origem = origem;

            public void Bola(Color cor, Vector3 lugar, Vector3 tamanho, Quaternion? giro = null)
            {
                var volta = giro ?? Quaternion.identity;
                Moldar(Formas.CaixaArredondada(Vector3.one, 0.5f, tamanho.x > 0.12f ? 8 : 5), cor, p => lugar + volta * Vector3.Scale(p, tamanho));
            }

            public void Caixa(Color cor, Vector3 lugar, Vector3 tamanho, float raio, Quaternion? giro = null)
            {
                var volta = giro ?? Quaternion.identity;
                Moldar(Formas.CaixaArredondada(tamanho, raio, 6), cor, p => lugar + volta * p);
            }

            /// <summary>Perfil em pares (raio, altura).</summary>
            public void Torno(Color cor, Vector3 lugar, Quaternion giro, int lados, params float[] pares)
            {
                var perfil = new Vector2[pares.Length / 2];
                for (var i = 0; i < perfil.Length; i++) perfil[i] = new Vector2(pares[i * 2], pares[i * 2 + 1]);
                Moldar(Formas.Tornear(perfil, lados), cor, p => lugar + giro * p);
            }

            /// <summary>Tufo que afina nas duas pontas, ao longo de uma curva.</summary>
            public void Mecha(Color cor, Vector3 inicio, Vector3 meio, Vector3 fim, float largura, float grossura) =>
                Curvar(Formas.CaixaArredondada(Vector3.one, 0.5f, 8), cor, inicio, meio, fim, largura, grossura);

            /// <summary>Tira de largura constante, ao longo de uma curva.</summary>
            public void Fita(Color cor, Vector3 inicio, Vector3 meio, Vector3 fim, float largura, float grossura) =>
                Curvar(Formas.CaixaArredondada(Vector3.one, 0.25f, 10), cor, inicio, meio, fim, largura, grossura);

            void Curvar(Mesh malha, Color cor, Vector3 inicio, Vector3 meio, Vector3 fim, float largura, float grossura) => Moldar(malha, cor, p =>
            {
                var t = p.y + 0.5f;
                var direcao = (Vector3.Lerp(meio, fim, t) - Vector3.Lerp(inicio, meio, t)).normalized;
                var lado = Vector3.Cross(direcao, Frente).normalized;
                var centro = Vector3.Lerp(Vector3.Lerp(inicio, meio, t), Vector3.Lerp(meio, fim, t), t);
                return centro + lado * (p.x * largura) + Vector3.Cross(lado, direcao) * (p.z * grossura);
            });

            /// <summary>A normal sai da própria deformação, medida em volta de cada vértice: vale para qualquer forma, torta ou espelhada.</summary>
            public void Moldar(Mesh malha, Color cor, Func<Vector3, Vector3> forma)
            {
                var inicio = vertices.Count;
                Vector3[] pontos = malha.vertices, retas = malha.normals;
                for (var i = 0; i < pontos.Length; i++)
                {
                    Vector3 ponto = pontos[i], reta = retas[i];
                    var lado = Vector3.Cross(reta, Mathf.Abs(reta.y) < 0.9f ? Vector3.up : Vector3.right).normalized * Passo;
                    var cima = Vector3.Cross(reta, lado);
                    var normal = Vector3.Cross((forma(ponto + lado) - forma(ponto - lado)).normalized, (forma(ponto + cima) - forma(ponto - cima)).normalized);
                    var lugar = forma(ponto);
                    var fora = forma(ponto + reta * Passo) - lugar;
                    vertices.Add(origem + lugar);
                    normais.Add((Vector3.Dot(normal, fora) < 0f ? -normal : normal).normalized);
                    cores.Add(cor.linear);
                }
                foreach (var indice in malha.triangles) triangulos.Add(inicio + indice);
                Object.DestroyImmediate(malha);
            }

            public Mesh Fechar(string nome)
            {
                var malha = new Mesh { name = nome };
                malha.SetVertices(vertices);
                malha.SetNormals(normais);
                malha.SetColors(cores);
                malha.SetTriangles(triangulos, 0);
                return malha;
            }
        }
    }
}
