# Jogar online

**Objetivo:** 3 ou 4 amigos, cada um no seu PC, entram por um código e jogam uma partida inteira.
**Spec:** `docs/superpowers/specs/2026-12-30-jogo-de-territorios-design.md`, seções 4, 6 e 7.
**Situação:** em construção.
**Prova feita em 30/12/2026:** sala criada pelo Unity Relay em `southamerica-east1`, código de 6 letras, 20 KB de ida e volta em 120 ms, projeto já ligado à conta do dono.

## Decisões

1. **Relay direto, sem Lobby nem Netcode for GameObjects.** O jogo só troca mensagens; não há objeto para replicar nem predição. `com.unity.services.multiplayer` 2.6.0 traz Relay, login anônimo e o Unity Transport. Um Lobby acrescentaria a troca automática de anfitrião, que a spec recusa, e um segundo registro de quem está na sala.
2. **O anfitrião é a única verdade.** Ele guarda a `Partida` inteira, confere toda jogada (de quem é a vez, se a regra deixa), sorteia e manda para cada um um `Lance`: a jogada, o resultado e o estado depois dela, já sem os segredos dos outros. Como cada lance leva o estado inteiro, ninguém sai de sincronia. O jogo do próprio anfitrião usa o mesmo caminho.
3. **Uma só mesa para os dois modos.** `Mesa`, `Batalha` e `Manobra` deixam de mexer na partida: pedem uma `Jogada` e mostram o `Lance` que volta. No mesmo PC ele volta na hora.
4. **Segredos.** Enquanto ninguém venceu, o estado de cada um troca as cartas dos outros por cartas viradas, os objetivos por `secreto`, e não leva o monte nem o descarte. Quando alguém vence, tudo se abre, e a tela do fim funciona igual.
5. **O arremesso.** Quem ataca manda como os dados saíram da mão (`PedidoDeArremesso`: lugar, velocidade, giro, área, semente). Cada PC refaz a física. As faces finais são sempre as do sorteio, mesmo que o caminho saia um pouco diferente.
6. **Quem assiste não trava ninguém.** Os lances entram em fila e esperam a animação e a cena atuais. Com a fila crescendo, a animação dobra a velocidade e depois é pulada.
7. **Lugar na mesa.** Cada instalação tem uma chave aleatória. O passe é o SHA-256 da chave com o identificador da mesa, e o anfitrião guarda só o hash do passe. Quem cai volta com o mesmo código para o mesmo lugar; quem chega com um passe já conectado derruba a ligação velha.
8. **O anfitrião pode passar a vez** de quem caiu, pela faixa de aviso, ou de quem foi embora sem fechar o jogo, pela pausa. As jogadas automáticas são as da seção 5 da spec. Tempo de turno fica para depois.
9. **Arquivo próprio.** A partida online do anfitrião fica em `sala.json`, separada da partida no mesmo PC.
10. **O tempo não para** com o menu aberto numa partida online.
11. **O que vem da rede não é confiável.** Limite de tamanho antes e depois de descomprimir (menor para o que vem de convidado), índices e nomes conferidos dos dois lados, limite de mensagens por segundo, e erro de formato derruba a ligação. Nomes perdem `<`, `>` e caracteres de controle.
12. **Uma jogada por vez.** A mesa não aceita outra até a resposta, e cada pedido leva o número do último lance visto: um pedido feito para um mapa que já mudou é recusado.
13. **O lugar só fica guardado durante a partida.** Na sala, e depois do fim, quem cai libera o lugar. A cor de quem está na sala não se toma.
14. **O fim não depende do anfitrião.** Depois que o lance da vitória chega, ninguém é tirado da tela, mesmo que ele saia. Cada um volta à sala quando quer. Se a ligação acabar com os dados da última batalha na mão, eles rolam sozinhos.
15. **Queda do anfitrião.** Se o serviço esquece a sala, ele abre outra com a mesma partida e mostra o código novo. Quem ficou esperando tem o botão "Usar outro código".
    Nome vazio ou repetido não impede o começo: o jogo completa ("Jogador 2", "Ana 2").
16. **Mesma versão.** Cada build tem um identificador (`Application.buildGUID`). Se não for o mesmo, a entrada é recusada com o pedido de atualizar.

## Peças

| Arquivo | O que faz |
|---|---|
| `Regras/Jogada.cs` | `Jogada` (tipo, origem, destino, quantos, cartas) e `Lance` (autor, jogada, ataque, troca, depois) |
| `Regras/Partida.cs` | `Jogar(Jogada, ISorteio) → Lance`, `EstadoPara(cor)`, `Assumir(estado)`, `JogadaAutomatica(sortear)` |
| `Rede/Pacote.cs` | assunto + conteúdo em JSON comprimido, com limites |
| `Rede/Linha.cs` | Unity Transport: escutar, ligar, enviar em ordem, saber quem caiu |
| `Rede/Mensagens.cs` | o que cada mensagem leva |
| `Rede/PelaInternet.cs` | `IRede` pelo Relay: login anônimo, abrir sala, entrar por código. Nos testes, `NesteComputador` faz o mesmo sem a internet |
| `Rede/Anfitriao.cs` | a sala, os lugares, a partida e quem recebe o quê. Não conhece a rede: recebe e devolve bytes |
| `Rede/Online.cs` | junta tudo para o `Principal`: criar, entrar, voltar sozinho, sair |

**Mensagens.** Do anfitrião: `Ola` (versão, mesa), `Recusa`, `Sala` (escalação, qual é o seu lugar), `Comeco` (escalação, estado, sua cor, nova), `Lance`, `Engano` (jogada recusada, e por quê), `Arremesso`, `Presenca` (quem está fora), `Fechou`. Do convidado: `Entrar` (versão, nome, passe, comandante e cor preferidos), `Escolha`, `Jogada`, `Arremesso`.

## Telas

- **Abertura:** botão "Jogar online".
- **Online:** nome, "Criar sala", código e "Entrar", e "Continuar a sala guardada" quando houver.
- **Sala:** a tela de seleção, com o código grande e "Copiar". Cada um mexe só na própria coluna. Lugar vazio diz "Esperando". Só o anfitrião começa, com 3 ou mais.
- **Partida:** a tela é sempre a de quem está no PC. Sem "Sou eu". Quem está fora aparece como "caiu" no topo. Uma faixa avisa quedas e, para o anfitrião, traz "Passar a vez". A pausa mostra o código.
- **Queda:** o convidado tenta voltar sozinho por 2 minutos. Se a sala fechou, o jogo diz e volta para a tela Online.

## Verificação

- Regras: jogada torta, fora da vez ou de carta repetida é recusada sem mudar nada; `EstadoPara` não contém segredo de outro (procurado no texto da mensagem inteira, numa partida jogada até o fim).
- Anfitrião: entrar, sala cheia, versão diferente, passe errado, queda e volta, passar a vez, lixo no lugar de mensagem.
- Rede local: quatro jogos ligados por UDP no mesmo PC, partida inteira de robôs, com quedas no meio.
- Serviço de verdade: três cópias geradas jogam pelo código, em processos separados. Uma é derrubada e volta; o anfitrião é derrubado e reabre a sala; o anfitrião congela por 80 segundos e a sala ganha outro código; e a janela dele fica minimizada por 80 segundos sem ninguém cair.
- Fica para o grupo: casas diferentes e gente de verdade.

## O que ficou de fora de propósito

- **Tirar alguém da sala.** Hoje só fechando e abrindo outra, com outro código.
- **Roubo de lugar.** Quem tem um jogo adulterado e convence outra pessoa a entrar na sala dele, com a mesma mesa, consegue o passe dela e o lugar dela naquela partida. Fechar isso muda o passe e o arquivo salvo.
- **Anfitrião trapaceiro.** A partida roda no computador dele, então ele consegue ver e mudar tudo.
