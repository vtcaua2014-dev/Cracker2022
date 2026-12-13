# Multiplayer — Photon Fusion 2 + Radmin VPN

## Estado atual

O projeto tem uma implementação experimental de salas **Host/Client**, com limite de **3 jogadores no total**. O Photon Fusion coordena a sessão e o host publica proxies dos personagens, placar, prontidão, largada e um seed comum para parte da geração da pista. O jogo original ainda simula movimento e física localmente em cada dispositivo. Portanto, esta versão **não deve ser descrita como sincronização completa e autoritativa** de obstáculos, colisões e cena.

## Requisitos de conexão

- Unity `2022.3.62f3` e Photon Fusion `2.1.4`.
- Um Fusion App ID válido em `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset` e acesso à internet para conectar ao Photon Cloud.
- Para tentar a rota direta: todos os participantes entram na mesma rede Radmin VPN. O host informa o **IPv4 virtual real do Radmin** e a porta UDP; não há IP de exemplo pré-preenchido.
- O Photon Cloud continua necessário para os modos online do Fusion. A Radmin não o substitui. O relay Photon fica permitido por padrão como fallback; a opção de cliente **Exigir conexão direta Radmin** desativa o relay.

## Preparar e testar

1. Abra o projeto no Unity e aguarde importação e compilação. O instalador de Editor cria `Assets/Resources/FusionMultiplayer/FusionRacePlayer.prefab` e o registra na tabela de prefabs do Fusion; se necessário, use `Tools > Cracker2022 > Regenerate Fusion Race Player Prefab`.
2. Confirme que o `AppIdFusion` pertence a uma aplicação Fusion 2 ativa. Não publique esse valor em issues ou logs públicos.
3. Em cada computador, conecte-se à internet e, para o teste Radmin, entre na mesma rede VPN. Inicie o jogo com a mesma build e conteúdo.
4. O host abre **Corrida online**, mantém ou gera um código, informa o seu IPv4 virtual do Radmin e a porta UDP (padrão `27015`) e seleciona **Criar sala (host)**. Compartilha com os clientes o código da sala e o endpoint Radmin.
5. Cada cliente informa o mesmo código e seleciona **Entrar na sala (cliente)**. Primeiro teste com relay permitido. Depois teste a rota direta marcando **Exigir conexão direta Radmin**; se houver falha nesse modo, confira se todos estão na mesma VPN e se o firewall do host permite tráfego UDP na porta informada.
6. Cada jogador marca **Estou pronto**; o host inicia após todos estarem prontos. A largada usa uma contagem regressiva de três segundos. **Sair da sala** encerra a conexão.

O anúncio do IPv4 Radmin por `StartGameArgs.CustomPublicAddress` ainda precisa ser validado numa partida real entre dois computadores. Não foi possível executar Unity Editor neste ambiente, portanto a compilação Unity, o spawn visual e a conexão direta não foram testados aqui.

## O que está sincronizado nesta etapa

- Sala Host/Client, limite de três participantes, prontidão e largada sincronizada.
- Proxies dos corredores: posição/rotação, índice de personagem, metragem, estado correndo/vivo e contador/tipo da última colisão são enviados ao host e publicados. Os personagens remotos recebem a skin selecionada; as animações remotas permanecem básicas.
- Um seed escolhido pelo host é usado por alguns seletores determinísticos de chunks e variantes/offsets de obstáculos, de modo que esses caminhos de geração produzam escolhas correspondentes em builds iguais.

## Lacunas importantes

- `Character`/`Game` e a física da corrida continuam sendo simulados localmente. O host aceita snapshots de clientes e publica seu estado; ele não executa nem valida a física completa do jogador. Contadores de colisão são reportados pelo cliente, não resultados autoritativos do host.
- `SpawnPointManager` e `InAirCoinsManager` ainda usam aleatoriedade local: pickups, moedas e power-ups podem diferir entre jogadores.
- Objetos móveis como `MovingTrain` e `MovingCoin` ainda se movem com a simulação local; seus transforms não são objetos de rede Fusion. Suas posições/animações podem divergir.
- A cena/pista não é carregada por `NetworkSceneManager`. Cada build carrega localmente o cenário existente; não há sincronização de troca de cena nem de conteúdo/build. O seed cobre apenas os seletores adaptados, não todos os estados do cenário.
- A solicitação de colisões compartilhadas, simulação física autoritativa e sincronização integral de obstáculos/cenário segue parcialmente atendida e exigiria adaptar a simulação legacy e os objetos móveis/pickups, além de testes reais em rede.

O PRNG determinístico é habilitado ao iniciar uma corrida online e desligado ao sair/encerrar a sessão. As flags locais de tutorial/hoverboard são normalizadas durante a corrida online e restauradas ao sair para preservar o caminho solo. Essa preservação também precisa de teste no Unity.

## Referências oficiais

- [Fusion 2 — Connection Encryption (Cloud e conexões diretas)](https://doc.photonengine.com/fusion/v2/manual/advanced/encryption)
- [Fusion 2 — Network Runner](https://doc.photonengine.com/fusion/v2/manual/network-runner)
- [Fusion 2 — Connection Process](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/connection-process)
- [Fusion 2 — Matchmaking e `CustomPublicAddress`](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking)
- [Fusion 2 — `StartGameArgs` API](https://doc-api.photonengine.com/en/fusion/current/struct_fusion_1_1_start_game_args.html)
- [Radmin VPN — Ajuda](https://www.radmin-vpn.com/help/)
