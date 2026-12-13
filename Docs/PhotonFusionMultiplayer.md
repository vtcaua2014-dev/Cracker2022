# Multiplayer — Photon Fusion 2

O projeto agora tem um primeiro modo de competição online por distância. Cada participante joga a corrida existente localmente; Fusion sincroniza a sala, os estados de prontidão, a largada e o placar de metros. O fluxo solo continua separado e não precisa de conexão.

## Como testar no Unity

1. Abra o projeto com Unity `2022.3.62f3` e aguarde a importação/compilação. O instalador de editor cria `Assets/Resources/FusionMultiplayer/FusionRacePlayer.prefab` automaticamente. Se necessário, use `Tools > Cracker2022 > Regenerate Fusion Race Player Prefab`.
2. Confirme em `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset` que `AppIdFusion` aponta para uma aplicação Fusion 2 ativa na conta Photon correta. O valor não deve ser copiado para issues públicas.
3. Execute o jogo em dois dispositivos/builds conectados à internet. No menu inicial, abra **Corrida online**, gere ou digite um código e escolha **Criar / entrar**. Compartilhe exatamente o mesmo código com os outros participantes.
4. Quando todos aparecerem na sala, cada pessoa toca **Estou pronto**. O anfitrião inicia a corrida depois que houver pelo menos dois participantes prontos; a largada usa um contador de três segundos.
5. Cada corredor joga a corrida local normal. O placar online exibe a distância de cada participante. **Sair da sala** encerra a conexão.

## Limites desta primeira etapa

O jogo original não tem simulação de jogador em rede. Para preservar o modo solo e evitar uma reescrita arriscada de `Game`, `Character` e `Track`, esta versão sincroniza prontidão, início e distância, mas não sincroniza colisões, obstáculos, personagens visíveis ou o estado do cenário. As partidas são independentes, então os jogadores devem iniciar a corrida juntos pelo botão de largada. O modo online usa salas por código; não há conta, lista pública de salas ou matchmaking por habilidade.

## Serviço externo

Partidas online com Photon Fusion 2 usam o **Photon Cloud** para conectar peers, manter sessões e encaminhar tráfego quando necessário. Isso exige internet e um Fusion App ID válido. O projeto já contém um valor no campo `AppIdFusion`, mas a validade desse valor e a configuração da conta precisam ser confirmadas no painel Photon. Para um protótipo Shared Mode não é preciso contratar ou manter um servidor de jogo próprio. Hosting dedicado é uma etapa separada, necessária apenas se o jogo migrar para uma arquitetura de servidores dedicados.

## Referências oficiais

- [Network Runner — Fusion 2](https://doc.photonengine.com/fusion/v2/manual/network-runner)
- [Shared Mode Player Input — Fusion 2](https://doc.photonengine.com/fusion/v2/manual/input/shared-mode-input)
- [Matchmaking — Fusion 2](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking)
- [Dedicated Servers — Fusion 2](https://doc.photonengine.com/fusion/v2/concepts-and-patterns/dedicated-server-overview)
Nesta primeira versão cada código de sala comporta uma corrida. Para repetir, encerre a sessão e crie/entre em uma nova sala; a próxima etapa pode adicionar reinício de rodadas e visuais sincronizados.
