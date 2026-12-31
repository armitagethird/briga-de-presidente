# Jogo de conquista de territórios: plano do jogo

Data: 2026-12-30. Situação: **em construção, marco 1**. O dono do projeto liberou o início. Nome do jogo: a definir (não será "War").

Como ler: **[Pedido]** é o que foi pedido. **[Proposta]** é escolha minha, aberta a correção. **[Construtor]** fica para quem for construir decidir.

## 1. O que é e por quê

Um jogo de tabuleiro digital inspirado no War, para jogar online com um grupo de amigos. **[Pedido]**

Ele existe porque o War Online oficial incomoda em quatro pontos: visual travado, servidores ruins, dificuldade para jogar com amigo e cara de antigo. O jogo dá certo se resolver esses quatro.

É um projeto de diversão. Não é para vender nem para atrair público.

## 2. Metas e limites

**Metas [Pedido]**
- Visual impressionante, com mapa meio 3D e animação quando algo acontece.
- Dados que parecem jogados por alguém em cima do mapa.
- Rodar liso.
- Entrar na partida do amigo com o mínimo de esforço.
- Programa nativo de PC, que os amigos baixam pelo GitHub.
- Começar pelo visual e construir o que está por trás na medida em que for preciso, para o dono do projeto ver cedo e dar opinião.

**Fora do escopo**
- Navegador, celular e Electron. **[Pedido]**
- Venda, loja, ranking e partida com desconhecidos. **[Proposta]**
- Bots, chat, replay, conta de usuário e servidor próprio na primeira versão. **[Proposta]**

**O que seria um fracasso mesmo funcionando**
- Ficar feio ou engasgar.
- Uma partida se perder porque alguém caiu.
- Animação bonita, mas tão longa que cansa.

**Limites**
- Só Windows 64 bits na primeira versão. **[Proposta]** O sistema dos amigos ainda não foi confirmado.
- Todos têm PC bom, segundo o dono do projeto. Nenhum foi medido.
- Tamanho total bem abaixo de 20 GB **[Pedido]**, e o arquivo de download abaixo de 2 GB, que é o limite do GitHub por arquivo.
- Nome, desenho do mapa, cartas e textos próprios. Regra de jogo não tem proteção no Brasil, mas a marca, a arte e os textos da Grow podem ter.

## 3. Caminhos avaliados

| Caminho | A favor | Contra |
|---|---|---|
| **Unity 6.7 (escolhido)** | Já instalado, C# é próximo de Java, ferramentas visuais prontas, sala por código no serviço da própria Unity | Download maior, código fechado, depende do serviço de conexão da Unity |
| Godot 4.8 | Aberto, leve, também chega no visual | Teria que montar a conexão entre amigos por fora |
| Bevy (Rust) | Nativo, em Rust | Sem editor visual oficial, muda muito entre versões |
| Three.js + Tauri | Perto do Angular | Roda num navegador embutido |

O dono do projeto escolheu Unity.

## 4. Como o jogo se parece

**Direção [Pedido]:** a Terra aberta como um atlas, cercada só de mar até onde a câmera alcança, com uma curvatura leve de globo. Sem mesa e sem espaço à vista. O terreno tem cara de imagem de satélite e a água é viva. O terreno fica natural: o dono aparece numa **borda brilhante** na cor do jogador.

**Abertura:** a partida começa com a Terra girando no espaço, que se desenrola no mapa plano. O globo é só enfeite, para o mundo inteiro ficar sempre à vista. **[Aprovado]**

**Tropas [Pedido]:** uma única peça por país, que muda de forma conforme a quantidade: soldado de 1 a 4, tanque de 5 a 9 e avião de hélice a partir de 10. A peça fica numa base escura com aro aceso na cor do dono e uma placa com o número exato.

Regras que mantêm tudo organizado:
- As peças têm o mesmo tamanho em todos os países, a mesma pose e o mesmo material fosco.
- O número é sempre claro sobre placa escura, e lê igual em neve, deserto e floresta.
- Onde a base não cabe (Islândia, Japão e Sumatra), ela fica no mar, ligada ao país por uma faixa acesa.
- Dados, seta de ataque e painéis seguem a mesma receita: corpo escuro, beirada na cor do jogador e informação em tom claro.

```
┌──────────────────────────────────────────────────────────────┐
│ ● Ana 12  ● Beto 10  ● Caio 11  ● Duda 9      Rodada 4  [≡]  │
│                                                              │
│              (mapa cercado de mar, em 3D)                   │
│          territórios em relevo, tropas com número,           │
│          mar em movimento, dados caindo aqui em cima         │
│                                                              │
│ [Objetivo]  [Cartas 3]                                       │
│ Vez de Ana: ATACAR        2x  [Pular]     [Encerrar ataque]  │
└──────────────────────────────────────────────────────────────┘
```

- **Câmera:** inclinada, com zoom, arraste e giro limitado. Aproxima sozinha nos ataques e volta.
- **Dono do território:** borda na cor do jogador e símbolo, para funcionar com daltonismo.
- **Tropas:** um número grande sempre legível, não um boneco por exército.
- **Interface:** nas bordas, no mesmo estilo das peças. O mapa é o centro.
  - **Estilo:** desenho animado de guerra. Placas inclinadas em tinta escura com beirada na cor de quem joga, contorno de adesivo claro no que está vivo, tecla com espessura no que se clica e listras no que está desligado.
  - **Comandante [Pedido]** grande embaixo à esquerda, saindo da placa. O globo girando virou enfeite, junto da rodada.
  - **Régua do mundo** embaixo do placar: 42 casas, com a parte de cada jogador.
  - **Placar [Pedido]:** territórios, exércitos e próximo reforço, com a conta explicada.
  - **Cartas [Pedido]** com símbolo e silhueta do país. A carta de um país que é do jogador fica na cor dele. O objetivo só aparece ao clicar.
  - **Informações e dicas [Pedido]:** gavetas à direita, com continentes e bônus, valor das peças e dicas da etapa atual.
  - No topo, a rodada e os jogadores. Embaixo, as etapas da vez.
- **Sons:** cada evento tem o seu. Volume de música e efeitos separados.

### O mar **[Aprovado por imagem]**

Azul-escuro, com brilho claro em volta dos países e frentes de onda nítidas que rolam em diagonal com um fio de espuma. Recusados: o realista com riscos brancos e o desenhado em azul vivo. O estilo está fechado; só mexer se for pedido.

### O mundo vivo **[Pedido]**

- Os países balançam de leve, como se o mapa respirasse. A altura para antes da ponta da seta de ataque.
- Sempre à vista: navios com rastro, gaivotas, nuvens com sombra e o vulcão da Islândia soltando fumaça.
- Também à vista: três aviões de carreira com rastro e um balão, em rotas que não tapam número de tropa.
- De vez em quando, um por vez: baleia, submarino, tempestade com raio, jato espião perto da câmera e cargueiro soltando caixotes de paraquedas.
- Tudo sai da frente quando os dados caem. É só enfeite: não aceita clique nem conhece as regras.

### Os comandantes **[Pedido]**

Caricaturas militares de presidentes, feitas por código, no mesmo traço. São sete, com o nome real levemente torcido: Capitão Bolsonabo, Tronald Dump, Ladrão Inácio, Vladimir Rasputin, Kim Jong-Boom, Javier Mileão e Emmanuel Macarron. O do jogador fica no canto esquerdo e troca com um clique; o rival aparece à direita durante a batalha. O rosto de cada um também fica na placa do jogador, no topo. Todos reagem ao resultado dos dados.

Modelos da internet, só gratuitos: a baleia é do Quaternius (CC0).

### Animações

| Evento | O que se vê |
|---|---|
| Escolher ataque | A origem se ergue e uma seta em arco vai até o alvo, visível a todos |
| Dados | Balançam na mão, caem no tabuleiro, quicam e se alinham em pares, maior contra maior |
| Baixas | Peças tombam e o número cai junto |
| Conquista | A borda pega fogo e troca de cor a partir da fronteira atacada, e as tropas marcham para dentro |
| Continente completo | Uma onda de luz percorre a borda |
| Reforço | Peças caem do alto e quicam |
| Troca de cartas | As três se juntam e viram tropas |
| Eliminação | A cor do jogador se apaga e as cartas vão para quem o eliminou |
| Vitória | O vencedor no pódio, com confete, e o objetivo secreto revelado, até alguém clicar |

Os comandantes entram em cena no começo da partida, na conquista, no continente fechado, na eliminação e na vitória. Na passagem da vez, na defesa que segura e na troca de cartas é só um balão no retrato, sem parar o jogo. Do mesmo lance passa só a cena mais importante, um clique pula, e em Dicas elas podem ser completas, curtas ou desligadas. As regras terminam antes de a cena começar.

**Ritmo [Proposta]:** o primeiro ataque contra um território tem a animação completa, e os seguintes no mesmo turno têm versão curta. Há velocidade 2x e botão de pular, individuais: acelerar no meu PC não muda o dos outros.

### Os dados

1. Clicar em "Atacar" confirma o ataque. O host sorteia e guarda os números. Os outros recebem só "ataque declarado", sem números, e veem os dados balançando.
2. O jogador segura, balança e solta com o mouse. Direção e força do gesto valem para o arremesso, nunca para o resultado. Há também um botão que joga sozinho.
3. O PC do atacante simula o arremesso com a física do Unity antes de mostrar e grava o movimento.
4. A malha de cada dado é girada para o número sorteado terminar em cima. Lados opostos continuam somando 7.
5. O host envia "ataque resolvido", com números e gravação juntos. Todos veem o mesmo arremesso.

A mão anda por toda a tela visível e os dados saem de onde ela os soltou, com a velocidade do gesto. Eles rolam por cima dos países, batem nas tropas e desviam. Se um deles parar torto ou encostado, o jogo simula de novo antes de mostrar, até 20 vezes. Depois disso conduz os dados para uma fileira, o que deve ser raro (menos de 1%).

O prazo é do host: 20 segundos sem segurar os dados, mais uma folga. Com eles na mão o prazo não corre. Vencido o prazo, ou se o atacante cair, o host resolve com um arremesso automático.

A gravação leva cerca de 20 amostras por segundo, com valores compactados, para caber na rede.

Um histórico mostra todas as rolagens, contra a suspeita de dado viciado.

## 5. Regras do modo tradicional

Para **4 jogadores [Pedido]**. Também aceita 3, para quando faltar alguém **[Proposta]**. O que está em "[Definição]" fecha casos que o tabuleiro resolve na conversa.

### Mapa

42 territórios em 6 continentes. A lista de fronteiras está no anexo A.

| Continente | Territórios | Bônus |
|---|---|---|
| América do Norte | 9 | 5 |
| América do Sul | 4 | 2 |
| Europa | 7 | 5 |
| África | 6 | 3 |
| Ásia | 12 | 7 |
| Oceania | 4 | 2 |

### Início
- Cada jogador escolhe uma das 6 cores.
- A ordem da mesa e quem recebe o primeiro território são sorteados. **[Definição]**
- Os territórios são sorteados igualmente. Com 4 jogadores, a divisão é 11, 11, 10 e 10.
- Cada território começa com 1 exército.
- Cada jogador recebe um objetivo secreto.
- Começa o jogador seguinte a quem recebeu o último território.
- Na primeira rodada só há reforço. Os ataques começam na segunda.

### Turno
1. **Troca de cartas**, se quiser. Com 5 cartas ou mais é obrigatória, até ficar com menos de 5.
2. **Reforço:** territórios divididos por 2, arredondado para baixo, mínimo 3. Bônus de continente só pode ser posto naquele continente.
3. **Ataque:** quantos quiser, entre territórios vizinhos, a partir de um com pelo menos 2 exércitos.
4. **Movimento:** entre territórios próprios vizinhos. No início da fase, 1 exército de cada território fica fixo como ocupação; só os demais andam, uma vez cada.
5. **Carta:** recebe 1 se conquistou ao menos um território no turno.

### Combate
- O atacante escolhe de 1 a 3 dados, no máximo o número de exércitos menos 1.
- O defensor joga sempre o máximo que puder, até 3, contando o último exército. É automático, para não esperar ninguém. **[Proposta]**
- Compara-se maior com maior. Empate é do defensor. Cada comparação perdida tira 1 exército.
- Ao conquistar, o atacante move de 1 até o número de exércitos que participaram do último ataque, no máximo 3, deixando 1 para trás.
- Exércitos que acabaram de conquistar não andam de novo na fase de movimento. **[Proposta; as fontes não são unânimes]**

### Cartas
- 42 cartas de território, 14 de cada um dos 3 símbolos, mais 2 coringas. O coringa vale qualquer símbolo e não dá exército extra de território.
- Troca-se 3 iguais ou 3 diferentes.
- Valor das trocas, em sequência única para a mesa toda: 4, 6, 8, 10, 12, 15, 20 e depois mais 5 por troca.
- Carta trocada de território que o jogador possui dá 2 exércitos naquele território.
- Quem elimina um jogador fica com as cartas dele. No fim do turno, depois da carta da conquista, quem passar de 5 descarta ao acaso até 5. **[Proposta]**
- Cartas trocadas e descartadas vão para o descarte. Quando o monte acaba, o descarte é embaralhado. Sem nenhuma das duas pilhas, ninguém recebe carta. **[Definição]**

### Objetivos
Conquistar:
1. Europa, Oceania e mais um continente.
2. Europa, América do Sul e mais um continente.
3. Ásia e América do Sul.
4. Ásia e África.
5. América do Norte e África.
6. América do Norte e Oceania.
7. 24 territórios.
8. 18 territórios com pelo menos 2 exércitos em cada.

Eliminar um jogador: 9 a 14, um objetivo por cor.

- Objetivos de cores fora da partida saem do sorteio. Com 4 jogadores sobram 12.
- Se a cor for a do próprio jogador, ou se outro a eliminar, o objetivo vira 24 territórios.
- O objetivo é conferido no início do turno do jogador e depois de cada ação dele. Na vez de outro, ninguém vence. **[Proposta]**
- Se só restar um jogador, ele vence na hora. **[Definição]**

### Vez interrompida
Vale quando o tempo acaba ou o host passa a vez. **[Definição]**
- Ataque já declarado é resolvido, e a conquista pendente move 1 exército.
- Troca obrigatória usa a primeira combinação válida.
- Reforço que sobrou é distribuído ao acaso entre os territórios permitidos, respeitando o bônus de continente.
- A carta merecida é entregue e a vez passa.

Fonte: bônus e valores de troca foram conferidos em fotos do tabuleiro da Grow. O restante vem de transcrições e blogs, não do manual oficial.

## 6. Jogar com os amigos

**Entrar:** abrir o jogo, digitar o apelido, "Criar sala" ou "Entrar com código". Sem conta e sem mexer no roteador. **[Pedido: o mínimo de esforço. Proposta: o código]**

**Quem cria a sala hospeda [ideia do dono do projeto]:** a partida roda no PC dessa pessoa. A conexão passa pelo Unity Relay, que tem servidor em São Paulo.

**Custo:** a faixa grátis cobre em média 50 pessoas simultâneas no mês. O tráfego grátis é proporcional ao uso, então o jogo envia eventos e gravações curtas, nunca a posição dos objetos o tempo todo. Sem cartão cadastrado, passar do limite bloqueia o serviço em vez de cobrar. **Não cadastrar cartão.**

**Se um convidado cair**
- O lugar fica guardado até o fim da partida.
- Ao voltar, o jogo tenta primeiro reconectar à sala em que ele estava e só depois entra pelo código. Ele recebe o estado atual, sem rever animações.
- Se for a vez dele, a partida espera. O host pode passar a vez dele. **[Proposta]**

**Se o host cair**
- A partida pausa para todos, com aviso claro.
- O jogo de cada um sai da sala antiga. O host reabre, escolhe a partida salva e manda um código novo. Cada um volta ao seu lugar.
- Se havia ataque sorteado e não mostrado, os dados são mostrados antes de as baixas aparecerem.
- O jogo não aceita a troca automática de host que o serviço da Unity faz, porque o novo host não teria a partida.
- O host pode exportar o arquivo salvo para outro amigo continuar. Esse arquivo contém os objetivos e cartas de todos. **[Proposta]**

**Limite conhecido:** o PC do host guarda os segredos de todos. O jogo não mostra, mas quem souber mexer poderia ver.

**Tempo de turno:** opcional, escolhido ao criar a sala, desligado por padrão. **[Proposta]**

**Versões:** o jogo recusa a entrada se as versões forem diferentes e diz para atualizar.

## 7. Como é feito por dentro

Um programa só, com quatro partes. As dependências andam em um sentido.

```
gesto → intenção → [Partida no host: valida, sorteia, salva] → eventos numerados
                              │ usa                                   │
                        [Regras em C# puro]            [Apresentação em cada PC: fila de animações]
                              │ lê
                        [Conteúdo: mapas, dados, sons]
```

- **Regras:** C# sem nada do Unity. Recebe estado e intenção, devolve erro ou lista de eventos. Os sorteios entram de fora, para os testes poderem fixá-los.
- **Partida:** o host valida toda intenção, inclusive de quem é a vez. Sorteia com gerador criptográfico, salva e envia os eventos.
- **Segredos:** cada PC recebe só o que o jogador pode ver. Objetivo e cartas dos outros não são enviados.
- **Eventos por jogador:** o mesmo número para todos, com conteúdo próprio. Quem ganha a carta vê qual é; os outros veem só que ele ganhou. Um teste confere que nenhuma mensagem leva segredo de outro.
- **Lugar na mesa:** a partida tem um identificador fixo, diferente do código da sala. Cada jogador guarda, por partida, um código aleatório que prova qual é o lugar dele. O host guarda só o hash. Quem perder o código volta com a liberação do host.
- **Apresentação:** toca os eventos em fila. Nunca decide regra e nunca espera a rede para desenhar.
- **Rede:** todo o código do serviço da Unity fica em um lugar só, para poder trocar. O host e o jogo no mesmo PC usam o mesmo caminho de mensagens.
- **Salvamento:** um arquivo por partida no PC do host, com versão do formato, gravado após cada ação, com a etapa pendente (ataque sorteado, avanço por escolher). A gravação troca o arquivo de uma vez, para uma queda no meio não corromper.
- **Apelidos:** tamanho limitado e exibidos como texto puro.

**Mapa é dado, não código [Proposta]**
- Um arquivo por mapa: territórios, continentes, bônus, fronteiras, ligações por mar, posição das tropas, objetivos e limite de jogadores.
- As fronteiras são linhas compartilhadas em longitude e latitude. Dois vizinhos usam a mesma linha, então não há fresta nem sobreposição. Um território pode ter várias partes, para as ilhas.
- O desenho foi feito à mão a partir da geografia real, com a divisão do jogo clássico. A Europa é ampliada e a ponta da Rússia continua para a direita. O traçado da Grow não é copiado.
- Uma ferramenta no editor (`Jogo > Montar mapa tradicional`) gera as peças 3D, a imagem de satélite, o relevo e a cena. O que ela gera pode ser refeito a qualquer momento.
- Testes conferem se toda fronteira vale nos dois sentidos, se tudo está ligado e se todo território tem peça.

**Tecnologia**
- Unity 6000.7.0f1, versão fixa durante o projeto. URP, C# e build Windows x64.
- A acrescentar no marco 3: Netcode for GameObjects (só para mensagens) e Multiplayer Services.
- UI Toolkit nos menus e painéis. Câmera e animações por código, shaders escritos à mão e partículas comuns.
- Run In Background ligado, senão a partida cai quando o host troca de janela.
- Bibliotecas de terceiros, só com necessidade demonstrada.

**GitHub**
- Repositório com `.gitignore` de Unity e Git LFS para arquivos pesados.
- Versões publicadas como zip em Releases. O jogo avisa quando há versão nova.
- O Windows deve alertar ao abrir, porque o programa não é assinado. A página de download explica isso.

## 8. Ordem de construção

Cada marco termina em algo para ver ou jogar, com opinião do dono do projeto antes do próximo.

1. **Um ataque bonito.** O mapa-múndi em 3D, com oceano, espaço, luz e câmera. Dá para atacar, jogar os dados com o mouse e ver a conquista, com som. Pronto quando:
   - um teste joga todos os valores muitas vezes e nenhum dado termina errado ou torto;
   - o jogo roda a 60 quadros por segundo em 1080p no PC de um amigo;
   - o tamanho do download foi medido;
   - **o dono do projeto aprovou o visual.**
2. **A interface inteira.** Todas as telas com dados de mentira. (O mapa de 42 territórios foi antecipado para o marco 1.) Dá para passear, clicar, ver cartas e objetivo e disparar cada evento por um painel de teste.
3. **Prova da conexão.** Dois PCs em casas diferentes entram por código e veem o mesmo arremesso, inclusive com o host minimizado por mais de 60 segundos. O teste usa o build final, porque o de desenvolvimento esconde o problema. O arremesso automático não pode aparecer no teste normal.
4. **Partida completa no mesmo PC.** De 3 a 4 jogadores revezando, do sorteio à vitória. Objetivo e cartas ficam escondidos até o jogador da vez confirmar que é ele. As regras têm testes automáticos. Salvar, fechar e retomar funciona em qualquer etapa. **[Construído em 30/12/2026, falta aprovação]** O comandante é escolhido uma vez só, na seleção, e fica até o fim. **[Pedido]**
5. **Partida completa online.** O grupo termina uma partida. Um convidado cai e volta, e o host fecha o jogo e retoma. **[Construído em 30/12/2026, testado pela internet entre três jogos no mesmo PC. Falta o grupo jogar de casas diferentes]**
6. **Acabamento.** Todas as animações e sons no nível do marco 1, velocidades, menu de qualidade gráfica e aviso de versão nova.
7. **Mapa expandido para 6.**

O marco 1 traz só o necessário de regra: comparar dados e trocar o dono.

## 9. Mapa expandido para 6 (marco 7)

**[Pedido]** Mapa maior, com mais divisões, porque 6 pessoas no tradicional ficam apertadas. Não foi encontrada versão da Grow com mapa bem mais dividido: a maior tem 43 territórios.

**[Proposta]**
- Mapa próprio com 60 territórios em 8 regiões, 10 por jogador. No tradicional com 6 seriam 7.
- Mesmas regras. Mudam os bônus e os objetivos: "24 territórios" vira cerca de 34, e "18 com 2 exércitos" vira cerca de 26.
- De 5 a 6 jogadores.

São números de partida, a ajustar jogando. O mapa terá um plano próprio quando chegar a hora. Até lá, o que importa é nada no código supor 42 territórios, 6 continentes ou 4 jogadores.

## 10. Riscos

- **Arte.** O motor não deixa o jogo bonito sozinho. O marco 1 testa isso antes de tudo.
- **Física dos dados.** Simular antes de mostrar precisa ser rápido o bastante. Um teste faz 300 arremessos no editor, com média abaixo de 60 ms. Falta medir no build.
- **Serviço da Unity.** Se mudar de preço ou acabar, ninguém entra. Por isso fica isolado em um lugar.
- **Experiência com Unity.** Não foi confirmada.

## 11. Em aberto

- Nome do jogo.
- Acabamento da direção de arte, com a opinião do dono do projeto sobre as peças.
- Se a partida pode continuar quando o host some de vez.
- De onde virão música e efeitos sonoros definitivos.
- Repositório público ou privado. Em repositório privado, só quem for convidado baixa.
- Sistema operacional dos amigos.

## Anexo A: fronteiras do mapa tradicional

São 79. A lista é igual em dois projetos independentes, e 78 delas aparecem claramente numa foto do tabuleiro atual da Grow. A exceção é Polônia/Iugoslávia com Oriente Médio, que no tabuleiro quase se tocam; aqui é uma rota por mar. Islândia com Suécia ficou de fora, porque o tabuleiro não mostra essa linha.

**Por terra**

- Alasca e Mackenzie
- Alasca e Vancouver
- Mackenzie e Vancouver
- Mackenzie e Ottawa
- Ottawa e Vancouver
- Califórnia e Vancouver
- Labrador e Ottawa
- Califórnia e Ottawa
- Nova Iorque e Ottawa
- Labrador e Nova Iorque
- Califórnia e Nova Iorque
- Califórnia e México
- México e Nova Iorque
- Colômbia/Venezuela e México
- Brasil e Colômbia/Venezuela
- Colômbia/Venezuela e Peru/Bolívia/Chile
- Brasil e Peru/Bolívia/Chile
- Argentina/Uruguai e Brasil
- Argentina/Uruguai e Peru/Bolívia/Chile
- Alemanha e Espanha/França/Itália
- Espanha/França/Itália e Polônia/Iugoslávia
- Alemanha e Polônia/Iugoslávia
- Moscou e Polônia/Iugoslávia
- Moscou e Suécia
- Moscou e Omsk
- Aral e Moscou
- Moscou e Oriente Médio
- Argélia/Nigéria e Egito
- Argélia/Nigéria e Sudão
- Argélia/Nigéria e Congo
- Egito e Sudão
- Congo e Sudão
- África do Sul e Sudão
- África do Sul e Congo
- Egito e Oriente Médio
- Aral e Oriente Médio
- Índia e Oriente Médio
- Aral e Omsk
- Aral e China
- Aral e Índia
- Dudinka e Omsk
- Mongólia e Omsk
- China e Omsk
- Dudinka e Sibéria
- Dudinka e Tchita
- Dudinka e Mongólia
- Sibéria e Tchita
- Sibéria e Vladivostok
- Tchita e Vladivostok
- China e Tchita
- Mongólia e Tchita
- China e Vladivostok
- China e Mongólia
- China e Índia
- China e Vietnã
- Índia e Vietnã

**Por mar**

- Alasca e Vladivostok
- Argélia/Nigéria e Brasil
- Groenlândia e Islândia
- Groenlândia e Mackenzie
- Groenlândia e Labrador
- Inglaterra e Islândia
- Inglaterra e Suécia
- Alemanha e Inglaterra
- Espanha/França/Itália e Inglaterra
- Argélia/Nigéria e Espanha/França/Itália
- Egito e Espanha/França/Itália
- Egito e Polônia/Iugoslávia
- Oriente Médio e Polônia/Iugoslávia
- Madagascar e Sudão
- África do Sul e Madagascar
- China e Japão
- Japão e Vladivostok
- Índia e Sumatra
- Bornéu e Vietnã
- Austrália e Sumatra
- Austrália e Bornéu
- Bornéu e Nova Guiné
- Austrália e Nova Guiné
