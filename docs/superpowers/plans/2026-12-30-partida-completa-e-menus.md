# Partida completa e menus

**Situação:** construído em 30/12/2026, com testes e versão gerada. Falta a opinião do dono do projeto.

**Objetivo:** abrir o jogo, escolher quem joga, jogar do sorteio à vitória no mesmo PC, sair e continuar depois.

**Spec:** `docs/superpowers/specs/2026-12-30-jogo-de-territorios-design.md`, seção 5 (regras) e marco 4.

**Pedidos novos do dono do projeto:** o personagem é escolhido uma vez só, na tela de seleção, e fica fixo até o fim da partida.

## Regras gerais

- Regra de jogo só em `Regras/`, em C# puro, com teste antes. A tela nunca decide regra.
- Um jogador **é** a cor dele (0 a 5). O tabuleiro, as cartas, os comandantes e as classes `jogador-N` já usam esse número. A ordem da mesa é uma lista de cores.
- Nenhum código supõe 4 jogadores nem 42 territórios. Objetivos e limite de jogadores ficam no arquivo do mapa.
- Nada de pacote novo. Placas, letras e tom iguais aos da HUD.

## Fluxo

```
Abertura ── Continuar ───────────────┐
   │                                 ▼
   ├─ Nova partida ─ Quem vai jogar? ─ Cena do começo ─ Passagem ─ Vez ─┐
   ├─ Como jogar                                          ▲             │
   ├─ Opções                                              └─────────────┤
   └─ Sair do jogo                                                      ▼
                       Abertura ◄─ Fim de jogo ◄─ Cena da vitória ◄─ venceu
```

| Tela | O que tem |
|---|---|
| Abertura | Nome do jogo, quatro comandantes, Continuar (só com partida salva, dizendo rodada e de quem é a vez), Nova partida, Como jogar, Opções, Sair do jogo |
| Quem vai jogar? | 3 ou 4 colunas na cor de cada um: comandante com setas para trocar, nome e as 6 cores. Personagem e cor nunca se repetem. Começar só com todos os nomes. Lembra a última mesa |
| Passagem | Faixa com o comandante de quem joga agora e o botão "Sou eu". Enquanto ela está aberta, cartas e objetivo não aparecem. Na primeira rodada ela avisa que o objetivo está no envelope: ele nunca abre sozinho, porque os amigos estão na mesma tela |
| Pausa | Esc ou o botão Menu, que toma o lugar de Sair e Reiniciar. Continuar, Opções, Como jogar, Começar de novo, Sair para o menu. O tempo para |
| Opções | Volume, tela cheia ou janela, animações |
| Fim de jogo | Quem venceu e, de cada jogador, objetivo revelado, territórios e exércitos. Jogar de novo ou voltar ao menu |

## Decisões

1. **Avanço depois da conquista.** A regra deixa mover de 1 a 3. Para não parar o jogo a cada conquista, avança o máximo e os botões 1, 2 e 3 ficam à disposição para mudar até a próxima ação.
2. **Salvar.** Um arquivo em `%LOCALAPPDATA%/JogoDeTerritorios` (pasta fixa: mudar o nome do jogo não perde a partida), com a escalação junto, gravado depois de cada ação, inclusive assim que o ataque é sorteado: fechar o jogo não desfaz dado ruim. A gravação troca o arquivo de uma vez. O arquivo só é apagado quando o fim de jogo aparece: fechar durante a vitória e continuar mostra a vitória. Arquivo estragado ou de outra versão é posto de lado, com aviso na abertura.
3. **Nome do jogo.** Provisório: "Briga de Presidente". Mora só em `MontadorDaCena.NomeDoJogo`, que vira o `productName`.
4. **Cartas viradas.** Fora do reforço a mão fica para baixo, e um clique espia.
5. **Perder partida só com aviso.** Começar outra por cima de uma guardada, ou começar de novo pela pausa, pede um segundo clique.
6. **Tempo.** Só o `Principal` mexe em `Time.timeScale`.
7. **Cor de quem joga** fica no painel da partida (`mesa` no UXML), nunca em volta dos menus: o UI Toolkit erra a cor quando `--dono` é redefinida três vezes em cadeia.

8. **O resultado sorteado não vaza.** A partida sabe quem venceu assim que o ataque é sorteado, e a tela só conta depois que os dados param.

**Fica para depois:** quem fecha o jogo com os dados na mão e continua encontra o mapa já mudado, sem ver a rolagem nem uma linha no histórico (a spec pede mostrar).

## Peças

**Regras (`Regras/`)**
- `Objetivo`: `continentes`, `maisUm`, `territorios`, `exercitos`, `eliminar`, `cor`. `Cumprido(partida, jogador)` e `Descrever(...)`.
- `Regulamento`: territórios, fronteiras, continentes, objetivos, mínimo e máximo de jogadores. Vem do mapa.
- `Partida`: `Comecar(regulamento, cores, sortear)`, `Retomar(regulamento, estado, sortear)`, `Estado()`; `TrocarCartas`, `Reforcar`, `Atacar`, `Avancar`, `Mover`, `PassarEtapa`; `Vez`, `Rodada`, `Etapa`, `Ordem`, `Vencedor`.
- `EstadoDaPartida`: tudo que é preciso para retomar em qualquer etapa, em campos simples.

**Apresentação (`Apresentacao/`)**
- `Demonstracao` vira `Mesa`: uma partida na tela, da cena do começo ao vencedor.
- `Principal`: começa o jogo e liga menu, mesa, pausa e arquivos.
- `Escalacao`: quem senta à mesa, sem repetir cor nem personagem.
- `Arquivos`: partida salva e última mesa.

**Interface (`Interface/`)**
- `Menu.uss`, `PainelDoMenu.cs` e o bloco `menu` do `Painel.uxml`: as telas acima, dentro do mesmo painel da HUD.

## Etapas

1. **Regras.** Testes: divisão igual do sorteio (14/14/14 e 11/11/10/10) com 1 exército em cada; começa o seguinte a quem recebeu o último; primeira rodada só reforço; cada objetivo cumprido e não cumprido; cor própria ou eliminada por outro vira 24 territórios; eliminar passa as cartas e pula a vez; vitória só na vez de quem cumpriu; avanço de 1 até o máximo; quem conquistou não anda de novo no movimento; ação fora de hora é recusada; ida e volta do estado em todas as etapas; milhares de lances ao acaso nunca travam a partida.
2. **Mesa.** Testes na cena: começar, passar a vez com passagem, vencer por objetivo, sair e continuar.
3. **Menus.** Testes: escalação; do botão Nova partida até a primeira vez só com cliques; pausa segura os cliques do mapa.
4. **Fim de jogo.** Teste: vencer mostra a cena, depois o resumo; jogar de novo sorteia outra partida com os mesmos lugares.
5. **Revisão, imagens em 16:9, 21:9 e 4:3, versão nova.**

## Atenção na revisão

1. A carta e o objetivo de um jogador nunca aparecem para o próximo antes do "Sou eu".
2. Vencer no meio de um ataque, ao colocar reforço, ao mover ou no começo da vez: uma cena só, e nada mais aceita clique.
3. Fechar o jogo com os dados na mão e continuar: o resultado sorteado vale.
4. Voltar ao menu no meio de uma animação não deixa sobra no mapa da próxima partida.
5. Eliminar alguém que joga antes na ordem não pula nem repete rodada.
