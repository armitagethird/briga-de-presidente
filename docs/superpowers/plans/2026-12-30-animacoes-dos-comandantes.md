# Animações com os comandantes

**Situação:** construído em 30/12/2026, com os bustos que já existiam e a faixa da conquista em todas (curta a partir da segunda no turno).

**O que ficou de fora:**

- A vitória só aparece para quem dominar o mapa inteiro. O objetivo secreto e o fim de jogo dependem da partida completa.
- Corpo inteiro para os bonecos.
- Na vitória cada um repete a mania que já tinha, em vez de ganhar uma cena nova.

**Objetivo:** quando algo importante acontece, os comandantes invadem a tela, fazem a cena deles e saem, sem atrasar a partida.

**Spec:** `docs/superpowers/specs/2026-12-30-jogo-de-territorios-design.md`

## Como fica

São três tamanhos, conforme a importância. Todos usam a linguagem da HUD nova: placa inclinada, raios na cor do dono, contorno de adesivo e letra pesada.

| Tamanho | O que ocupa | Duração |
|---|---|---|
| **Estalo** | Só o canto do comandante: ele pula da placa e solta um balão | 1,2 s, e o jogo não para |
| **Faixa** | Uma tira inclinada no meio da tela, com os dois frente a frente. O mapa continua visível em cima e embaixo | 2 s na primeira vez do turno, 0,9 s nas seguintes |
| **Tela cheia** | Tudo | 3 a 6 s |

A faixa da conquista:

```
            ______________________________________________
           /  raios azuis        ESTOURO    raios vermelhos /
          /  [Bolsonabo]      CONQUISTOU!      [Rasputin]  /
         /   rindo, entra       Colômbia       chorando,  /
        /    pela esquerda                     é empurrado/
       /_________________________________________________/
```

## As cenas

| Quando | Tamanho | O que acontece |
|---|---|---|
| Começo da partida | Tela cheia, 5 s | Os quatro entram um a um, cada um com o seu cacoete, nome e cor. No fim as placas voam para o topo e viram a HUD |
| Começa a vez de alguém | Estalo | O comandante entra na placa e o balão diz "Vez de Teo" |
| Conquistou um território | Faixa | Quem ganhou entra rindo e empurra o outro para fora da tela |
| Defesa segurou e o ataque perdeu tudo | Estalo, no lado do defensor | O defensor ri e o atacante fica vermelho |
| Trocou cartas | Estalo | As três cartas voam para a mão dele e viram "+4" |
| Fechou um continente | Faixa, 2,5 s | Só o dono, com o nome do continente e o bônus. A onda de luz corre pela borda no mapa |
| Perdeu um continente | Nada na tela | O estalo do rosto na placa do topo basta |
| Eliminou um jogador | Tela cheia, 3,5 s | O eliminado vira adesivo rasgado, a cor dele se apaga e as cartas passam para o outro |
| Venceu | Tela cheia, até clicar | O vencedor no pódio com confete, os outros atrás com a cara que merecem, e o objetivo secreto revelado |

Cada comandante ganha uma cena própria de vitória, com o que já tem na mão: o Bolsonabo vira a lata de leite condensado, o Inácio morde o espeto, o Mileão liga a motosserra, o Kim espia pelo binóculo, o Dump faz joinha, o Rasputin abraça o urso e o Macarron tira o chapéu.

## Para não cansar

- Um clique pula. O botão 2x também acelera.
- Conquistas seguidas no mesmo turno usam a versão curta.
- Só uma cena por vez. Se conquistar, fechar continente e eliminar acontecerem juntos, passa só a maior.
- Uma opção em Dicas: completas, curtas ou desligadas.
- Quando houver rede, cada um pula a sua sem mudar a dos outros.

## O que decidir

1. **Busto ou corpo inteiro.** Sugiro começar com o busto que já existe, grande na tela: ele já ri, chora, sua e se irrita. Corpo inteiro exige modelar pernas e braços de sete personagens. Caberia numa segunda leva, só para a vitória.
2. **Conquista em todas ou só na primeira do turno.** Sugiro todas, com a versão curta a partir da segunda.

## Construção

Regras gerais: nada de pacote ou modelo novo, 60 quadros por segundo em 1080p, e nenhuma cena muda ou atrasa uma regra. O resultado já está decidido quando ela começa.

### Etapa 1: a fila de cenas

- Criar `Apresentacao/Cena.cs`: `enum Ocasiao { Vez, DefesaSegurou, Troca, Conquista, Continente, Eliminacao, Inicio, Vitoria }`, em ordem de importância, e `readonly struct Cena(Ocasiao, int autor, int alvo, string texto)`.
- Criar `Apresentacao/FilaDeCenas.cs`: `Pedir(Cena)`, `Cena? Proxima()`, `NovoTurno()`, `float Duracao(Cena)`.
- Testes: das cenas pedidas no mesmo lance sai só a mais importante; a segunda conquista do turno dura 0,9 s; depois de `NovoTurno()` volta a 2 s; no modo desligado não sai nenhuma, menos a vitória.

### Etapa 2: a faixa da conquista

- Criar `Interface/PainelDasCenas.cs`: `Mostrar(Cena, RenderTexture autor, RenderTexture alvo, float duracao)`, `Pular()`, `bool Aberto`. Usa `Chapa` e os retratos de `ComandanteVisual`.
- Ligar em `Demonstracao`, no fim da batalha (`batalha.Terminou`).
- Testes: conquistar abre a faixa com os dois nomes certos; o clique fecha e não atravessa para o mapa; reiniciar no meio não deixa nada na tela.
- **Parar aqui e mostrar no jogo.** O ritmo desta cena define o das outras.

### Etapa 3: os estalos

- Vez, defesa que segurou e troca de cartas, no retrato que já está no canto.
- Teste: durante um estalo dá para clicar no mapa normalmente.

### Etapa 4: continente e eliminação

- Detectar o continente fechado comparando `Placar.PorContinente` de antes e depois do lance.
- Testes: fechar um continente pede a cena uma vez só; eliminar tem prioridade sobre conquistar.

### Etapa 5: começo e vitória

- O começo pode ser feito já. A vitória depende da partida completa, com objetivo e fim de jogo, que ainda não existe. Até lá ela só aparece para quem ficar sozinho no mapa.
- Testes: a vitória só fecha com clique; o objetivo aparece nela.

### Etapa 6: sons e acabamento

- Um som por cena, feito como os atuais, e a opção completas, curtas ou desligadas.
- Medir quadros por segundo com a tela cheia aberta.

## Atenção na revisão

1. Clicar para pular não pode iniciar um ataque no país que está atrás.
2. Reiniciar ou passar a vez com uma cena aberta: ela some na hora.
3. Conquista que também elimina: só a cena da eliminação, e as cartas passam mesmo se a pessoa pular.
4. Com a gaveta aberta e em 21:9 ou 4:3, a faixa cobre a largura toda.
5. Trocar de comandante logo antes: a cena mostra o novo, não o antigo.
