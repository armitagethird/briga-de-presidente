using System;
using System.Linq;
using UnityEngine;

namespace Jogo.Apresentacao
{
    public enum Som { Escolha, Seta, Batida, Par, Baixa, Conquista, Passo, Estalo, Faixa, Eliminacao, Inicio, Vitoria }

    /// <summary>Sons provisórios, feitos por conta matemática em vez de gravação. Serão trocados quando houver sons de verdade.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Sons : MonoBehaviour
    {
        const int Taxa = 44100;
        const int Variacoes = 4;
        const float VolumeDaCena = 0.7f, Sumir = 0.15f;
        // Ré maior.
        static readonly float[] NotasDoAcorde = { 146.8f, 220f, 293.7f, 370f };

        AudioClip[][] clipes;
        AudioSource fonte, cena;
        bool calando;

        void Awake()
        {
            fonte = GetComponent<AudioSource>();
            cena = gameObject.AddComponent<AudioSource>();
            clipes = Enum.GetValues(typeof(Som)).Cast<Som>().Select(som => Enumerable.Range(0, som < Som.Estalo ? Variacoes : 1).Select(variacao =>
            {
                var onda = Onda(som, variacao);
                var clipe = AudioClip.Create($"{som} {variacao}", onda.Length, 1, Taxa, false);
                clipe.SetData(onda, 0);
                return clipe;
            }).ToArray()).ToArray();
        }

        void OnDestroy()
        {
            foreach (var clipe in clipes.SelectMany(c => c)) Destroy(clipe);
        }

        public void Tocar(Som som, float volume = 1f) => fonte.PlayOneShot(clipes[(int)som][UnityEngine.Random.Range(0, Variacoes)], volume);

        /// <summary>As cenas têm uma fonte só delas, para o som sair junto com a cena.</summary>
        public void TocarCena(Som som)
        {
            (cena.clip, cena.volume, calando) = (clipes[(int)som][0], VolumeDaCena, false);
            cena.Play();
        }

        public void CalarCena() => calando = true;

        void Update()
        {
            if (!calando) return;
            cena.volume -= VolumeDaCena * Time.unscaledDeltaTime / Sumir;
            if (cena.volume > 0f) return;
            cena.Stop();
            calando = false;
        }

        public static float[] Onda(Som som, int variacao)
        {
            var sorte = new System.Random((int)som * 100 + variacao);
            var tom = 1f + (variacao - 1.5f) * 0.04f;
            var grave = 0f;
            return som switch
            {
                Som.Escolha => Gerar(0.09f, t => 0.5f * Nota(880f, t) * Cair(t, 0.018f)),
                Som.Seta => Gerar(0.32f, t => 1.6f * Abafar(Mathf.Lerp(0.04f, 0.3f, t / 0.32f)) * Mathf.Sin(Mathf.PI * t / 0.32f)),
                Som.Batida => Gerar(0.12f, t => 0.5f * Chiado() * Cair(t, 0.004f) + (0.35f * Nota(1850f, t) + 0.25f * Nota(3120f, t) + 0.15f * Nota(4700f, t)) * Cair(t, 0.016f)),
                Som.Par => Gerar(0.18f, t => (0.5f * Nota(520f, t) + 0.25f * Nota(1390f, t)) * Cair(t, 0.035f)),
                Som.Baixa => Gerar(0.45f, t => 0.75f * Nota(42f + 14f * Cair(t, 0.05f), t) * Cair(t, 0.11f) + 0.9f * Abafar(0.12f) * Cair(t, 0.05f)),
                Som.Conquista => Gerar(1.5f, t => 0.7f * Abafar(0.08f) * Mathf.Clamp01(t * 5f) * Cair(t, 0.3f) + Acorde(t) * Mathf.Clamp01((t - 0.15f) * 12f) * Cair(Mathf.Max(t - 0.3f, 0f), 0.35f)),
                Som.Estalo => Gerar(0.22f, t => 0.6f * Nota(420f + 900f * t, t) * Cair(t, 0.05f) + 0.3f * Chiado() * Cair(t, 0.006f)),
                Som.Faixa => Gerar(0.9f, t => 1.5f * Abafar(Mathf.Lerp(0.05f, 0.35f, t / 0.25f)) * Mathf.Clamp01(1f - t / 0.28f) + Mathf.Clamp01((t - 0.22f) * 40f) * (0.8f * Nota(60f, t) * Cair(Mathf.Max(t - 0.22f, 0f), 0.12f) + Metais(t - 0.22f, 293.7f) * Cair(Mathf.Max(t - 0.22f, 0f), 0.22f))),
                // Três notas descendo e a última escorregando: perdeu, coitado.
                Som.Eliminacao => Gerar(2.1f, t => Metais(t, 233f) * Trecho(t, 0f, 0.36f) + Metais(t, 220f) * Trecho(t, 0.4f, 0.76f) + Metais(t, 208f) * Trecho(t, 0.8f, 1.16f) + Metais(t, 196f - 9f * Mathf.Max(t - 1.2f, 0f)) * Trecho(t, 1.2f, 2.05f)),
                // Rufo de caixa que cresce e cai num acorde.
                Som.Inicio => Gerar(3f, t => 0.7f * Chiado() * Mathf.Exp(-Mathf.Repeat(t, 0.055f) / 0.014f) * Mathf.Clamp01(t / 1.7f) * (t < 1.75f ? 1f : 0f) + (t < 1.8f ? 0f : (0.9f * Nota(55f, t) + 1.2f * Acorde(t)) * Cair(t - 1.8f, 0.4f))),
                Som.Vitoria => Gerar(2.8f, t => Metais(t, 293.7f) * Trecho(t, 0f, 0.16f) + Metais(t, 293.7f) * Trecho(t, 0.2f, 0.36f) + Metais(t, 293.7f) * Trecho(t, 0.4f, 0.56f) + Metais(t, 370f) * Trecho(t, 0.6f, 0.95f) + Metais(t, 329.6f) * Trecho(t, 1f, 1.2f) + (Metais(t, 440f) + Acorde(t)) * Trecho(t, 1.25f, 2.7f)),
                _ => Gerar(0.12f, t => 0.8f * Abafar(0.1f) * Cair(t, 0.02f) + 0.35f * Nota(95f, t) * Cair(t, 0.03f)),
            };

            float Nota(float frequencia, float t) => Mathf.Sin(2f * Mathf.PI * frequencia * tom * t);
            float Chiado() => (float)sorte.NextDouble() * 2f - 1f;
            float Abafar(float abertura) => grave += (Chiado() - grave) * abertura;
            // Com harmônicos, para lembrar metais.
            static float Acorde(float t)
            {
                var soma = 0f;
                foreach (var nota in NotasDoAcorde)
                    for (var h = 1; h <= 4; h++) soma += Mathf.Sin(2f * Mathf.PI * nota * h * t) / (h * h);
                return soma * 0.11f;
            }
            static float Metais(float t, float frequencia)
            {
                var soma = 0f;
                for (var h = 1; h <= 6; h++) soma += Mathf.Sin(2f * Mathf.PI * frequencia * h * t) / h;
                return soma * 0.22f;
            }
            static float Trecho(float t, float de, float ate) => Mathf.Clamp01((t - de) * 60f) * Mathf.Clamp01((ate - t) * 14f);
            static float Cair(float t, float tempo) => Mathf.Exp(-t / tempo);
        }

        static float[] Gerar(float duracao, Func<float, float> amostra)
        {
            const float saida = 0.01f;
            var onda = new float[(int)(duracao * Taxa)];
            for (var i = 0; i < onda.Length; i++)
            {
                var t = i / (float)Taxa;
                onda[i] = Mathf.Clamp(amostra(t), -1f, 1f) * Mathf.Clamp01((duracao - t) / saida);
            }
            return onda;
        }
    }
}
