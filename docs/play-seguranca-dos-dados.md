# Play Store: privacidade e segurança dos dados

Notas para o dono, de 29/12/2026. Este arquivo não é para publicar. A base é o código e as páginas do Google sobre [dados do usuário](https://support.google.com/googleplay/android-developer/answer/10144311) e [segurança dos dados](https://support.google.com/googleplay/android-developer/answer/10787469). Não é parecer jurídico.

## Antes de publicar a política

- [ ] **E-mail de contato:** preencher na política. Ele fica público, então vale criar um só para o app.
- [ ] **Data:** preencher, e tirar a palavra "Rascunho".
- [ ] **Nome:** a política precisa citar o app ou o desenvolvedor como aparece na loja. Se a conta for de organização (Azincourt), trocar o responsável.
- [ ] **Crianças:** confirmar que o público-alvo declarado na loja não inclui crianças.
- [ ] **Endereço público:** página aberta, sem login, sem bloqueio por país e que não seja PDF. O GitHub Pages do repositório serve.
- [ ] **Dentro do app:** a loja exige um link ou o texto também no app. O lugar é a tela Sobre.

- [ ] **Pacote sem a atualização própria:** a loja não aceita app que se atualiza por fora dela. Gere com `-p:StoreBuild=true`: saem a consulta ao GitHub, a seção na tela Sobre e a permissão `REQUEST_INSTALL_PACKAGES`. Confira com `aapt2 dump permissions`.

## Permissões do APK de Release

`INTERNET`, `CAMERA`, `RECORD_AUDIO`, `VIBRATE`, `ACCESS_NETWORK_STATE` e, até o Android 12, leitura e gravação de arquivos.

O APK do GitHub tem também a `REQUEST_INSTALL_PACKAGES`, para abrir a própria atualização. Ela não entra no pacote da loja.

A `INTERNET` entrou no manifesto em 29/12/2026, para os vídeos por link e as imagens da internet em documentos. YouTube, Vimeo e link direto foram testados num Release.

## Rascunho do formulário

Para o Google, "coletar" é tirar o dado do aparelho, mesmo que ele vá para outra empresa por um componente do app.

| Assunto | Resposta sugerida | Motivo |
|---|---|---|
| Fotos, vídeos, documentos, favoritos e preferências | Não coletados | Ficam no aparelho |
| Dados digitados nos exemplos | Não coletados | Não são gravados nem enviados, fora a busca de pacotes, abaixo |
| Player do YouTube e do Vimeo | **Conferir:** declarar o que os players recebem (endereço IP, identificadores do aparelho e uso) | A página é aberta numa WebView montada pelo app, e isso conta como coleta |
| Busca de pacotes do NuGet | **Conferir:** o texto digitado vai para a API da Microsoft, só para responder à busca | Histórico de busca no app, opcional; o app não o guarda |
| Áudio da fala para texto | **Conferir:** na dúvida, declarar "gravações de voz", opcional e para o funcionamento do app | O serviço do sistema pode usar a internet, e não achei uma regra do Google sobre esse caso |
| Procura por versão nova no GitHub | Não declarar | Não existe no pacote da loja (`StoreBuild`) |
| Compartilhar e abrir no navegador | Não declarar | A pessoa pede a transferência |
| Dados criptografados no envio | **Conferir:** um link direto de vídeo pode ser `http` | YouTube e Vimeo usam `https` |
| Pedido para apagar dados | Não se aplica | Não há conta nem servidor |

## O que muda a política

Rever os dois arquivos ao acrescentar: login, servidor ou sincronização, estatística, anúncio, localização, biblioteca que acessa a internet ou permissão nova.
