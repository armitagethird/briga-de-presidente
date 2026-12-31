# Briga de Presidente

Jogo de conquista de territórios para 3 ou 4 amigos, cada um no seu PC. Caricaturas de presidentes, dados jogados na tela e um mapa-múndi para brigar.

![Partida em andamento](docs/imagens/partida.jpg)

## Baixar e jogar

1. Baixe o arquivo `.zip` da [versão mais recente](../../releases/latest).
2. Clique com o botão direito nele e escolha **Extrair tudo**. O jogo não abre direito de dentro do zip.
3. Abra `Jogo.exe`.

O Windows pode mostrar "O Windows protegeu o computador", porque o jogo não tem assinatura paga. Clique em **Mais informações** e depois em **Executar assim mesmo**.

Precisa de Windows 10 ou 11 de 64 bits e cerca de 150 MB livres. Não instala nada e não pede conta.

## Jogar online

1. Todos baixam a **mesma versão**. Versões diferentes não entram na mesma sala.
2. Uma pessoa clica em **Jogar online**, **Criar sala**, e manda o código para os outros.
3. Os outros clicam em **Jogar online**, digitam o código e clicam em **Entrar**.

![Sala com o código](docs/imagens/sala.jpg)

A partida roda no PC de quem criou a sala, então essa pessoa deixa o jogo aberto até o fim.

**Se alguém cair,** é só entrar de novo com o mesmo código: o lugar fica guardado. **Se cair quem criou a sala,** essa pessoa abre o jogo, clica em **Jogar online**, **Continuar a sala guardada**, e manda o código novo. A partida segue de onde parou.

Também dá para jogar em um PC só, revezando, em **Neste computador**.

## Mexer no código

Feito em Unity **6000.7.0f1**. Abra esta pasta pelo Unity Hub e a cena em `Assets/Jogo/Cenas`.

| Pasta | O que tem |
|---|---|
| `Assets/Jogo/Regras` | As regras, em C# puro |
| `Assets/Jogo/Rede` | Salas e partida online |
| `Assets/Jogo/Apresentacao` | O que se vê: mesa, batalha, comandantes, cenas |
| `Assets/Jogo/Interface` | Telas e menus |
| `Assets/Jogo/Testes` | Testes automáticos |
| `docs/superpowers` | O plano do jogo e as decisões |

Quem fizer a própria versão precisa ligar o projeto à própria conta da Unity em **Project Settings > Services**, porque as salas usam o serviço de lá.

## Créditos

- Baleia: [Quaternius](https://poly.pizza/m/JGFwp6xWgk), CC0.
- Fonte Liberation Sans: SIL Open Font License.

Os comandantes são caricaturas de humor. O jogo não tem ligação com as pessoas retratadas nem com a marca War, da Grow.
