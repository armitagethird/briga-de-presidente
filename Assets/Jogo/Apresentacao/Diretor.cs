using System.Collections.Generic;
using System.Linq;
using Jogo.Interface;

namespace Jogo.Apresentacao
{
    /// <summary>Põe os comandantes em cena: o humor de cada um, o som e a hora de abrir e fechar o palco.</summary>
    public sealed class Diretor
    {
        const float EntreComemoracoes = 3.3f;

        readonly FilaDeCenas fila = new();
        readonly PainelDasCenas palco;
        readonly Sons sons;
        Cena atual;
        float relogio;
        int comemoracoes;

        public Diretor(PainelDasCenas palco, Sons sons) => (this.palco, this.sons) = (palco, sons);

        /// <summary>Quem está na mesa, na ordem dela.</summary>
        public IReadOnlyList<Ator> Elenco { get; set; }

        /// <summary>Tem cena passando ou esperando.</summary>
        public bool Ocupado => palco.Aberto || !fila.Vazia;

        public ModoDasCenas Modo { get => fila.Modo; set => fila.Modo = value; }

        public void Pedir(Cena cena) => fila.Pedir(cena);

        public bool Passando(Ocasiao ocasiao) => palco.Aberto && atual.Ocasiao == ocasiao;

        public void NovoTurno() => fila.NovoTurno();

        /// <summary>Tira tudo da tela na hora e esquece o que ainda ia passar.</summary>
        public void Parar()
        {
            fila.Limpar();
            palco.Fechar();
            sons.CalarCena();
        }

        public void Andar(float passo, float ritmo)
        {
            if (palco.Aberto)
            {
                // A vitória espera o clique, então não há o que acelerar.
                if (atual.Ocasiao != Ocasiao.Vitoria) passo *= ritmo;
                relogio += passo;
                Atuar();
                palco.Andar(passo);
                if (palco.Saindo) sons.CalarCena();
            }
            else if (palco.Pronto && fila.Proxima() is { } proxima)
            {
                (atual, relogio, comemoracoes) = (proxima.cena, 0f, 0);
                palco.Mostrar(atual, proxima.duracao, Elenco);
                sons.TocarCena(SomDe(atual.Ocasiao));
                Reagir();
            }
        }

        /// <summary>O humor de quem aparece quando a cena abre.</summary>
        void Reagir()
        {
            switch (atual.Ocasiao)
            {
                case Ocasiao.Vez:
                    Comandante(atual.Autor).Sentir(Humor.Feliz);
                    break;
                case Ocasiao.DefesaSegurou:
                case Ocasiao.Conquista:
                case Ocasiao.Continente:
                case Ocasiao.Eliminacao:
                    Comandante(atual.Autor).Sentir(Humor.Triunfante);
                    if (atual.Alvo != Cena.Ninguem) Comandante(atual.Alvo).Sentir(atual.Ocasiao == Ocasiao.DefesaSegurou ? Humor.Bravo : Humor.Triste);
                    break;
            }
        }

        /// <summary>No começo cada um entra com a sua mania. Na vitória quem ganhou alterna a mania e a gargalhada até alguém clicar.</summary>
        void Atuar()
        {
            if (atual.Ocasiao == Ocasiao.Inicio)
            {
                for (; comemoracoes < Elenco.Count && relogio >= palco.Entrada(comemoracoes); comemoracoes++) Elenco[comemoracoes].Comandante.Exibir();
            }
            else if (atual.Ocasiao == Ocasiao.Vitoria && relogio >= comemoracoes * EntreComemoracoes)
            {
                foreach (var ator in Elenco)
                {
                    if (ator.Cor != atual.Autor) ator.Comandante.Sentir(Humor.Triste);
                    else if (comemoracoes % 2 == 0) ator.Comandante.Sentir(Humor.Triunfante);
                    else ator.Comandante.Exibir();
                }
                comemoracoes++;
            }
        }

        ComandanteVisual Comandante(int cor) => Elenco.First(ator => ator.Cor == cor).Comandante;

        static Som SomDe(Ocasiao ocasiao) => ocasiao switch
        {
            Ocasiao.Conquista or Ocasiao.Continente => Som.Faixa,
            Ocasiao.Eliminacao => Som.Eliminacao,
            Ocasiao.Inicio => Som.Inicio,
            Ocasiao.Vitoria => Som.Vitoria,
            _ => Som.Estalo,
        };
    }
}
