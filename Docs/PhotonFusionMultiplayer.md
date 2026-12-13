# Multiplayer — Photon Fusion 2 + Radmin VPN

## Estado da implementação

O projeto mantém o modo solo original e inclui salas experimentais **Host/Client** com limite de **3 jogadores no total**. O host controla o estado de sala, prontidão, largada e publicação dos proxies. A corrida legacy (`Character`/`Game`) ainda executa sua movimentação, física e detecção de colisões localmente em cada cliente. Portanto, esta versão **não é uma simulação autoritativa completa**.

Versões verificadas nos arquivos do projeto:

- Unity `2022.3.62f3`.
- Photon Fusion `2.1.4.2500` (SDK importado em `Assets/Photon/Fusion`, não pelo Package Manager).

## Requisitos de conexão

- Um Fusion App ID válido em `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset` e acesso à internet para conectar ao Photon Cloud.
- Para testar Radmin, todos os participantes entram na mesma rede Radmin VPN. O host informa seu IPv4 virtual e uma porta UDP.
- O Photon Cloud continua necessário para criar/descobrir a sessão. Radmin VPN não substitui o serviço de matchmaking do Fusion.
- O cliente permite relay por padrão. A opção **Exigir conexão direta Radmin** desativa o fallback para Photon Relay; se não houver caminho direto compatível, a conexão falha.

### Limite importante do endpoint Radmin

O código preenche `StartGameArgs.CustomPublicAddress` com o IPv4 informado. Na API do Fusion, esse campo é descrito como um endereço público/reflexivo customizado; a documentação não garante que um IPv4 privado de uma interface VPN como Radmin seja usado como rota direta válida. Assim, **Radmin direto continua experimental e não confirmado**. Uma conexão concluída com relay desativado confirma que não houve fallback para Relay, mas não prova, por si só, que os pacotes passaram pela interface Radmin. Comece testando com relay permitido e valide o caminho direto em dois computadores na mesma VPN.

## Preparar e testar

1. Abra o projeto no Unity e aguarde importação/compilação. O instalador de Editor cria `Assets/Resources/FusionMultiplayer/FusionRacePlayer.prefab` e registra o prefab no Fusion; se necessário, use `Tools > Cracker2022 > Regenerate Fusion Race Player Prefab`.
2. Confirme que o `AppIdFusion` pertence a uma aplicação Fusion 2 ativa. Não publique o valor em issues ou logs públicos.
3. Inicie o jogo com a mesma build e conteúdo em todos os computadores. Para o teste Radmin, conecte-os à mesma rede VPN.
4. O host abre **Corrida online**, informa o código da sala, o IPv4 virtual Radmin e a porta UDP (padrão `27015`) e seleciona **Criar sala (host)**.
5. Cada cliente informa o mesmo código e seleciona **Entrar na sala (cliente)**. Primeiro teste com relay permitido. Só depois teste **Exigir conexão direta Radmin**; se falhar, confira VPN, endpoint anunciado e regra UDP no firewall do host.
6. Todos marcam **Estou pronto**. O host inicia a contagem regressiva de três segundos. **Sair da sala** encerra a sessão.

## O que é sincronizado nesta etapa

- Sala Host/Client, limite de três participantes, prontidão, capitão e contagem regressiva da largada.
- Proxies dos corredores: posição/rotação, índice de personagem, metragem, estado correndo/vivo, contador e tipo da última colisão reportada.
- Nome do clip de animação atualmente dominante e estados visuais de hoverboard, jetpack, Super Sneakers e Coin Magnet. Os clips são reproduzidos localmente no proxy; a fase/tempo exato da animação não é sincronizado.
- Seleção de chunks da pista por seed e coordenada de mundo, evitando depender apenas do momento do frame em que cada cliente solicita o próximo chunk.
- Seleção de pickups por seed e contexto do SpawnPoint. Daily Letters são desativadas durante corridas online porque dependem do progresso diário de cada conta.
- Mudanças de faixa das moedas de jetpack usam seed, coordenada de mundo e índice do segmento.
- O host rejeita snapshots não finitos, valores extremos e deslocamentos incompatíveis com um limite de plausibilidade. Isso é uma filtragem básica de snapshots, **não** substitui a simulação física autoritativa nem valida colisões reais.
- `NetworkSceneManagerDefault` é passado ao `NetworkRunner`. No início da sessão, o código registra a cena ativa como `Single` e as demais cenas atualmente carregadas como `Additive`, preservando o fluxo legado `LoadScene` + `Merge` quando ambas estão carregadas ao iniciar a sala.

## Lacunas e restrições

- `Character`/`Game`, movimentação, gravidade, colisões, pickups coletados, pontuação e morte ainda são calculados localmente. O host recebe snapshots de clientes; não simula nem confirma o resultado físico da corrida.
- Contadores e tipos de colisão continuam sendo relatos do cliente. Um cliente modificado ainda pode mentir sobre uma colisão, desde que respeite os limites superficiais do snapshot.
- `MovingTrain` e `MovingCoin` não são `NetworkObject`; seus transforms/tempos de movimento não são replicados. O comportamento local depende de o cenário e os eventos de cada participante permanecerem alinhados.
- O scene manager sincroniza o conjunto de cenas carregadas ao iniciar a sessão. Transições posteriores ainda feitas por `Application.LoadLevel*` não se tornam automaticamente transições de rede; futuras trocas de fase devem usar `NetworkRunner.LoadScene`/`UnloadScene`.
- O seed só cobre os seletores adaptados. Diferenças de build, prefab, conteúdo, timing de powerups ou eventos de corrida ainda podem causar divergência entre pistas.
- O limite de deslocamento do snapshot é uma proteção heurística e precisa ser ajustado com medições reais de velocidade/latência. Não é anticheat e não deve ser tratado como validação de gameplay.
- O prefab de jogador é gerado pelo instalador de Editor. O arquivo gerado não é incluído no ZIP fonte atual; abrir o projeto no Editor é parte da preparação antes de build.

## Validação desta entrega

Foi feita revisão estática dos scripts e das APIs/documentação incluídas no SDK Fusion `2.1.4.2500`. O ambiente de edição desta tarefa não contém Unity Editor nem compilador C#; por isso não foi possível confirmar compilação Unity, importação/serialização de prefab, Play Mode, build de player, teste de dois/três peers, desconexão/reentrada ou tráfego Radmin real. Esses testes continuam obrigatórios antes de considerar o multiplayer pronto.

## Referências

- [Fusion 2 — Scene Loading](https://doc.photonengine.com/fusion/v2/manual/scene-loading)
- [Fusion 2 — Connection Encryption](https://doc.photonengine.com/fusion/v2/manual/advanced/encryption)
- [Fusion 2 — Network Runner](https://doc.photonengine.com/fusion/v2/manual/network-runner)
- [Fusion 2 — Connection Process](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/connection-process)
- [Fusion 2 — Matchmaking e `CustomPublicAddress`](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking)
- [Fusion 2 — `StartGameArgs` API](https://doc-api.photonengine.com/en/fusion/current/struct_fusion_1_1_start_game_args.html)
- [Radmin VPN — Ajuda](https://www.radmin-vpn.com/help/)
