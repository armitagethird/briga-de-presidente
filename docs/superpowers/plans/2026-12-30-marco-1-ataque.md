# Marco 1: um ataque bonito. Plano de construção

> **Para agentes:** executar com superpowers:executing-plans, na mesma sessão. Só existe um editor Unity, então as tarefas são em sequência.

**Objetivo:** o mapa-múndi em 3D, aberto no espaço, onde dá para atacar, jogar os dados com o mouse e ver a conquista, com som.

**Arquitetura:** regras em C# puro decidem os números. A apresentação toca o resultado. O mapa é um arquivo de dados, e uma ferramenta do editor gera as peças 3D e a cena.

**Tecnologia:** Unity 6000.7.0f1, URP, Input System, UI Toolkit, TextMeshPro, Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-30-jogo-de-territorios-design.md`

## Regras gerais

- Tudo do jogo fica em `Assets/Jogo/`. Nomes do domínio em português.
- Nenhum pacote novo, asset baixado ou biblioteca de terceiros neste marco.
- O resultado dos dados é sorteado antes do arremesso. O gesto nunca muda o número.
- Lados opostos do dado somam 7.
- 60 quadros por segundo em 1080p.
- Nada supõe 4 territórios ou 2 jogadores fora do arquivo do mapa e da cena.
- Fora deste marco: turnos, reforço, cartas, objetivos, rede e salvamento.

## Atenção na revisão

1. Clicar ou soltar o mouse durante uma animação: não pode iniciar outro ataque.
2. Soltar os dados sem mover o mouse, ou fora da janela: o arremesso ainda sai e cai na área.
3. Atacar até sobrar 1 exército: o jogo impede em vez de deixar o território com 0.
4. Reiniciar no meio de um ataque: volta ao estado inicial, sem dado ou peça sobrando.
5. Conquista com 1, 2 ou 3 dados: move no máximo o que participou e deixa 1 para trás.

## Arquivos

| Pasta em `Assets/Jogo` | Responsabilidade |
|---|---|
| `Regras/` | `Combate`, `Tabuleiro`, `Sorteio`. Sem Unity. |
| `Mapa/` | `DefinicaoDeMapa` (JSON) e `GeradorDePeca` (contorno para malha) |
| `Dados/` | `OrientacaoDoDado`, `SimuladorDeArremesso`, `Arremesso`, `DadoVisual`, `MaoDeDados` |
| `Apresentacao/` | Território, tropas, câmera, efeitos, sons, interface e a sequência do ataque |
| `Shaders/` | Território, miniatura, mar, rota, espaço |
| `Editor/` | `MontadorDaCena`: gera malhas, materiais e cena |
| `Mapas/` | `tradicional.json` |
| `Testes/` | EditMode e PlayMode |

---

### Tarefa 1: Regras do combate

**Produz:**
- `Combate.Comparar(IReadOnlyList<int> ataque, IReadOnlyList<int> defesa) -> ResultadoDoCombate { int BaixasAtaque; int BaixasDefesa; }`
- `Combate.MaximoDeDadosDeAtaque(int exercitos)` e `MaximoDeDadosDeDefesa(int exercitos)`
- `Tabuleiro.Atacar(string origem, string alvo, int dados, ISorteio sorteio) -> AtaqueResolvido { Ataque[], Defesa[], Baixas, bool Conquistou, int Movidos }`
- `ISorteio.Dado() -> 1..6`, com `SorteioCriptografico`

- [ ] Testes primeiro: maior com maior; empate é da defesa; 3x1 compara um par só; atacante com 2 exércitos joga no máximo 1 dado; território com 1 não ataca; vizinho próprio ou não vizinho é recusado; conquista move de 1 até o número de dados e deixa 1.
- [ ] Ver falhar, implementar, ver passar.

### Tarefa 2: Mapa e peças

**Produz:**
- `DefinicaoDeMapa.Ler(string json)`: arcos compartilhados, territórios, vizinhos, âncora das tropas.
- `GeradorDePeca.Gerar(IReadOnlyList<Vector2> contorno, ParametrosDaPeca p) -> Mesh`

Territórios vizinhos usam o mesmo arco, então não há fresta. O chanfro recua o contorno em anéis e funde os vértices que se cruzariam.

- [ ] Testes: vizinhos valem nos dois sentidos; todo contorno fecha; a âncora cai dentro do território; a área do topo fica entre 80% e 100% da área do contorno; nenhum triângulo do topo aponta para baixo.
- [ ] Ver falhar, implementar, ver passar.

### Tarefa 3: Espaço, oceano, peças, luz e cena

**Produz:** menu `Jogo/Montar mapa tradicional`, que gera `Assets/Jogo/Cenas/tradicional.unity`.

- [ ] Shaders de território (satélite, borda na cor do dono, cor nova que se espalha de um ponto, destaque), oceano e espaço.
- [ ] Uma peça por país (soldado, tanque, avião) com base e placa, luz do sol e pós-processamento.
- [ ] Conferir por captura de tela e ajustar até ficar bom.

### Tarefa 4: Dados

**Produz:**
- `OrientacaoDoDado.Girar(int faceQueCaiu, int valorSorteado) -> Quaternion`
- `SimuladorDeArremesso.Simular(PedidoDeArremesso) -> Arremesso` (posições, rotações, batidas, face final)

Os dados caem na área plana do mar, para nenhum parar torto numa borda de território. O simulador usa uma cena de física separada, repete até 20 vezes e, se não der, usa um arremesso montado por código.

- [ ] Testes: as 36 combinações de face e valor terminam com o valor em cima; 300 arremessos com gestos variados terminam planos, separados e dentro da área; gesto nulo funciona; medir o tempo de cada simulação.
- [ ] Ver falhar, implementar, ver passar.

### Tarefa 5: O ataque

**Consome:** tudo acima.

- [ ] Escolher origem e alvo, com seta em arco e destaque dos vizinhos inimigos.
- [ ] Escolher 1 a 3 dados, segurar, balançar e soltar. Arremesso automático após 10 segundos. Botão "Jogar por mim".
- [ ] Dados em pares, baixas, conquista com cor que se espalha e tropas marchando.
- [ ] Sons sintetizados por código, provisórios.
- [ ] Interface: tropas, resultado, histórico, 2x, pular e reiniciar.

### Tarefa 6: Conferir

- [ ] Todos os testes passam e o console fica sem erro.
- [ ] Jogar a sequência no editor por script: ataque com baixa, ataque com conquista, reiniciar no meio.
- [ ] Gerar o build Windows e medir tamanho e quadros por segundo.
- [ ] Revisão do código por agentes que não o escreveram.
- [ ] Mostrar ao dono do projeto e ouvir a opinião.
