using System;
using System.Collections.Generic;
using System.Linq;
using Jogo.Interface;
using Jogo.Mapa;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jogo.Apresentacao
{
    /// <summary>As duas etapas sem dados: colocar o reforço e mover tropas. Cada clique vale 1 exército, e segurar repete.</summary>
    public sealed class Manobra : MonoBehaviour
    {
        const float EsperaParaRepetir = 0.4f, EntreRepeticoes = 0.09f;
        /// <summary>O segundo toque de um clique duplo em "Sou eu" cairia no mapa, e um exército colocado não volta.</summary>
        const float FolgaDoClique = 0.5f;
        const float AlturaDaEscolha = 0.14f, AlturaDoPulo = 0.35f, DuracaoDoPulo = 0.35f;

        [SerializeField] Sons sons;

        readonly Dictionary<string, float> pulos = new();
        DefinicaoDeMapa mapa;
        Color[] cores;
        Dictionary<string, TerritorioVisual> territorios;
        PainelDaBatalha painel;
        Partida partida;
        string titulo, depois, origem, segurado, guardado;
        bool minha;
        string[] acesos = { };
        float proximaRepeticao, desde;

        public event Action<Jogada> Pediu;

        /// <summary>O pedido ainda não teve resposta. Um clique feito nesse meio tempo fica guardado.</summary>
        public bool Travada { get; set; }

        public void Configurar(Sons sons) => this.sons = sons;

        public void Abrir(DefinicaoDeMapa mapa, Color[] cores, IEnumerable<TerritorioVisual> territorios, PainelDaBatalha painel)
        {
            (this.mapa, this.cores, this.painel) = (mapa, cores, painel);
            this.territorios = territorios.ToDictionary(t => t.Id);
        }

        Tabuleiro tabuleiro => partida.Tabuleiro;
        Reforco reforco => partida?.Reforco;
        Movimento movimento => partida?.Movimento;
        int eu => partida.Vez;

        public void Parar()
        {
            Assentar();
            if (origem != null) territorios[origem].Erguer(0f);
            foreach (var id in acesos) territorios[id].Destacar(0f);
            (partida, origem, segurado, guardado, acesos) = (null, null, null, null, Array.Empty<string>());
        }

        /// <summary>Liga a etapa de reforço ou de movimento da partida.</summary>
        /// <param name="depois">O que se diz quando não sobra nada para colocar.</param>
        /// <param name="minha">Falso se quem está na vez joga em outro computador: aqui só se assiste.</param>
        public void Comecar(Partida partida, string titulo, string depois, bool minha)
        {
            Parar();
            (this.partida, this.titulo, this.depois, this.minha, desde) = (partida, titulo, depois, minha, Time.unscaledTime);
            Acender();
            Mostrar();
        }

        /// <summary>A volta da pausa.</summary>
        void OnEnable() => desde = Time.unscaledTime;

        void Update()
        {
            Pular();
            if (!minha || reforco == null && movimento == null || Mouse.current is not { } mouse) return;
            var apontado = Mira.Territorio(mouse, painel);
            var clicou = mouse.leftButton.wasPressedThisFrame && Time.unscaledTime > desde + FolgaDoClique && !painel.Cobre(mouse.position.ReadValue());
            if (Travada)
            {
                if (clicou) guardado = apontado;
                return;
            }
            if (clicou || guardado != null)
            {
                var alvo = clicou ? apontado : guardado;
                guardado = null;
                segurado = Clicar(alvo) ? alvo : null;
                proximaRepeticao = Time.unscaledTime + EsperaParaRepetir;
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                Clicar(null);
            }
            else if (!mouse.leftButton.isPressed || apontado != segurado)
            {
                segurado = null;
            }
            else if (segurado != null && Time.unscaledTime >= proximaRepeticao)
            {
                proximaRepeticao = Time.unscaledTime + EntreRepeticoes;
                if (!acesos.Contains(segurado) || !Clicar(segurado)) segurado = null;
            }
            foreach (var id in acesos) territorios[id].Destacar(id == apontado ? 1f : Mira.Convite);
        }

        /// <summary>Devolve se pediu para colocar ou mover algum exército.</summary>
        public bool Clicar(string id)
        {
            if (!minha || Travada) return false;
            if (reforco != null) return Colocar(id);
            return movimento != null && Andar(id);
        }

        bool Colocar(string id)
        {
            if (id == null || reforco.Restam == 0) return false;
            if (!reforco.Pode(id))
            {
                painel.MostrarAviso(tabuleiro.Dono(id) != eu ? $"{Nome(id)} não é seu. Clique num país que esteja piscando." : $"{Nome(id)} está fora do continente. {OQueFalta()}");
                return false;
            }
            Pediu?.Invoke(Jogada.Reforcar(id));
            return true;
        }

        bool Andar(string id)
        {
            if (id != null && origem != null && movimento.Pode(origem, id))
            {
                Pediu?.Invoke(Jogada.Mover(origem, id));
                return true;
            }
            var recusa = id == null || id == origem || movimento.PodeSair(id) ? null : Recusa(id);
            Escolher(id == null || id == origem || recusa != null ? null : id);
            if (recusa != null) painel.MostrarAviso(recusa);
            return false;
        }

        void Escolher(string id)
        {
            if (origem != null) territorios[origem].Erguer(0f);
            origem = id;
            if (origem != null)
            {
                territorios[origem].Erguer(AlturaDaEscolha);
                sons.Tocar(Som.Escolha, 0.5f);
            }
            Acender();
            Mostrar();
        }

        /// <summary>Um exército andou de um país a outro.</summary>
        public void Moveu(string de, string para)
        {
            territorios[de].MostrarTropa(cores[eu], tabuleiro.Exercitos(de));
            if (origem != null && movimento?.Soltos(origem) is null or 0) Escolher(null);
            Chegou(para);
        }

        /// <summary>Entraram exércitos no país.</summary>
        public void Chegou(string id)
        {
            territorios[id].MostrarTropa(cores[eu], tabuleiro.Exercitos(id));
            pulos[id] = Time.time;
            sons.Tocar(Som.Passo, 0.6f);
            Acender();
            Mostrar();
        }

        void Acender()
        {
            foreach (var territorio in territorios.Values) territorio.Destacar(0f);
            if (!minha) return;
            acesos = territorios.Keys.Where(id => reforco != null ? reforco.Pode(id) : origem == null ? movimento.PodeSair(id) : movimento.Pode(origem, id)).ToArray();
            if (origem != null) territorios[origem].Destacar(1f);
        }

        void Mostrar()
        {
            if (!minha)
            {
                painel.Mostrar(Momento.Assistindo, titulo, 0, 0);
                painel.MostrarAviso(movimento != null ? "Movendo as tropas." : reforco.Restam > 0 ? $"Colocando o reforço. Falta pôr {Contar(reforco.Restam)}." : "Reforço colocado.");
                return;
            }
            painel.Mostrar(Momento.Escolha, origem == null ? titulo : $"{Nome(origem)}, {Contar(movimento.Soltos(origem))} para mover", 0, 0);
            painel.MostrarAviso(reforco != null ? OQueFalta()
                : origem != null ? "Clique no vizinho que vai receber. Segure para mover vários."
                : acesos.Length > 0 ? "Clique no país de onde as tropas saem, ou passe a vez."
                : "Nada para mover. Passe a vez.");
        }

        string OQueFalta()
        {
            if (reforco.Restam == 0) return depois;
            var presos = string.Join(" e ", reforco.Presos.Select(p => $"{p.exercitos} só em {p.continente}"));
            return $"Falta colocar {Contar(reforco.Restam)}{(presos == "" ? "" : $", {presos}")}. Clique num país seu; segure para pôr vários.";
        }

        string Recusa(string id) =>
            tabuleiro.Dono(id) != eu ? $"{Nome(id)} não é seu."
            : movimento.Soltos(id) == 0 ? $"Ninguém em {Nome(id)} pode andar: 1 sempre fica, e quem chegou agora espera a próxima vez."
            : $"{Nome(id)} não tem vizinho seu.";

        void Pular()
        {
            foreach (var (id, inicio) in pulos.ToArray())
            {
                var t = (Time.time - inicio) / DuracaoDoPulo;
                territorios[id].Saltar(t < 1f ? AlturaDoPulo * (1f - t) * Mathf.Abs(Mathf.Cos(t * Mathf.PI * 1.5f)) : 0f);
                if (t >= 1f) pulos.Remove(id);
            }
        }

        void Assentar()
        {
            foreach (var id in pulos.Keys) territorios[id].Saltar(0f);
            pulos.Clear();
        }

        string Nome(string id) => mapa.Territorio(id).nome;

        internal static string Contar(int exercitos) => exercitos == 1 ? "1 exército" : $"{exercitos} exércitos";
    }
}
