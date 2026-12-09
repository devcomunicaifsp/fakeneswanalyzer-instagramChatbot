# InstaFakeAnalyzer

## 📜 Descrição

O **InstaFakeAnalyzer** é uma aplicação desktop desenvolvida em C# com WinForms/WPF que se conecta a uma API REST para combater a disseminação de fake news. O sistema permite que usuários:

-   ✅ **Cadastrem novas notícias** para análise.
-   🔍 **Validem notícias existentes** no banco de dados, marcando como verdadeiras ou falsas, com justificativas.
-   🤖 **Consultem um chatbot com inteligência artificial**, que analisa uma notícia e retorna uma avaliação automática, além de uma justificativa baseada em IA.

O projeto promove o uso de inteligência artificial aliada à curadoria humana para verificação de informações.

---

## 🏗️ Tecnologias Utilizadas

-   💻 **C# (.NET) — WinForms / WPF**
-   🧠 **Inteligência Artificial via Endpoint de IA**
-   🔧 **HTTPClient** para comunicação com backend
-   ♻️ **Injeção de Dependência (DI)**

---

## 🔗 Funcionalidades Principais

### 📥 Cadastro de Notícias

-   Permite inserir novas notícias no banco.
-   As notícias ficam com status **"Não Verificada"** até serem avaliadas.

### ✅ Verificação Manual de Notícias

-   Exibe uma notícia aleatória ainda não verificada.
-   Usuário Verificador pode:
    -   Marcar como **"Fake News"** ou **"Verdadeira"**.
    -   Inserir uma **justificativa** ou alterar a da IA sobre o motivo da validação.
-   Após salvar, uma nova notícia é carregada para continuar o processo.

### 🤖 Consulta à IA (Chatbot)

-   Envia uma notícia para um modelo de IA treinado para avaliar seu conteúdo.
-   A IA retorna:
    -   Se a notícia parece **falsa** ou **verdadeira**.
    -   Uma **justificativa textual** explicando sua análise.
-   A nova pergunta(noticia) e justificativa da IA são salvas no banco e marcadas para analise dos verificadores.

---

## 🚀 Como Executar o Projeto

### É NECESSÁRIO TER A API RODANDO PARA O FUNCIONAMENTO DO CLIENT, CASO SEJA LOCALMENTE A APIURL DEVERÁ SER

`http://localhost:5170/api` (Ajustar a porta conforme necessário)

### 🔧 Client (Interface)

1.  Clone o repositório da API.
2.  Configure o `appsettings.json` com os dados da api (base url e apiurl).
3.  Build o Projeto
4.  Execute ou Debug

### Configurar o provedor de IA da API

A API escolhe primeiro o provedor em `AI:Provider` e tenta, em ordem, os provedores listados em `AI:FallbackProviders` se houver falha transitória. Exemplo: Gemini como principal e DeepSeek como alternativa:

```json
"AI": {
  "Provider": "Gemini",
  "FallbackProviders": ["DeepSeek"]
}
```

Para usar o Gemini, configure `AI:Gemini:Model` (por padrão, `gemini-flash-latest`) e defina a chave fora do arquivo de configuração, na variável de ambiente `AI__Gemini__ApiKey`. Feche e abra novamente o terminal depois de criar uma variável de ambiente do Windows. O DeepSeek via OpenRouter precisa da própria chave em `AI__DeepSeek__ApiKey`; a chave do Gemini não serve para ele. O fallback ocorre para indisponibilidade HTTP (429/5xx), timeout, falha de rede ou resposta JSON inválida. Erros de configuração e autenticação não fazem fallback, para não mascarar credenciais incorretas.

Para executar a API, abra um terminal na pasta `InstaFakeAnalyzer` e rode `dotnet run`. Para voltar ao DeepSeek, altere `AI:Provider` para `DeepSeek`; a chave correspondente deve estar configurada separadamente.

### Eventos repetidos do Instagram

O webhook deduplica eventos usando o ID `message.mid`, mantendo até 10.000 IDs concluídos por 24 horas na memória do processo. Isso impede chamadas duplicadas ao analyzer quando o Instagram reenvia a mesma mensagem ou a entrega em formatos diferentes. A lista em memória é reiniciada quando a API reinicia; eventos sem `message.mid` não podem ser deduplicados.

Após a confirmação inicial ao usuário, as análises são enfileiradas e processadas em segundo plano; o webhook não fica aguardando o Gemini antes de responder à Meta. A fila comporta até 100 mensagens em memória e é perdida se o processo da API for encerrado antes do processamento. Se a análise falhar, o bot envia uma mensagem informando que o serviço está indisponível e que o usuário pode tentar novamente.

Se o Gemini devolver JSON truncado ou inválido, o analyzer repete a solicitação uma vez com um limite de saída maior. Se continuar inválido, a API retorna HTTP 502 e não salva uma análise como se tivesse sido concluída. Erros temporários do Gemini (HTTP 429, 500, 502, 503 ou 504) recebem uma repetição automática, respeitando o `Retry-After` quando enviado (com espera limitada a 5 segundos). Se o provedor continuar indisponível, a API retorna erro e a análise não é gravada como concluída.

Os timeouts dos provedores são limitados para permitir o failover antes que a chamada interna do webhook expire:
20 segundos por tentativa do Gemini, 30 segundos para DeepSeek e 90 segundos para a API interna.

Antes de chamar o provedor principal ou qualquer fallback, a API pesquisa a alegação na Web usando a Brave Search API,
independente dos provedores de IA, e passa os trechos de até cinco resultados e suas referências a todos os analyzers.
A resposta enviada ao Instagram contém somente a síntese, sem lista de links. Se a pesquisa não retornar fontes
utilizáveis, os analyzers recebem instrução explícita para não afirmar que a alegação foi confirmada ou desmentida.
Configure uma chave própria da Brave Search API na variável de ambiente `AI__Research__ApiKey`; a chave do Gemini ou
OpenRouter não serve para a busca. Região, idioma e endpoint podem ser ajustados em `AI:Research:Country`,
`AI:Research:Language` e `AI:Research:BaseUrl`. Isso evita consumir a cota do Gemini para pesquisar, embora a análise
de IA ainda use as chaves e cotas configuradas para Gemini/DeepSeek.

### Azure SQL e banco local de teste

O esquema exportado do Azure é do SQL Server. A API mapeia as tabelas existentes `dbo.Noticia` e `dbo.Usuario`;
as tabelas existentes `dbo.Categoria` e `dbo.ConfiguracaoIA` também são consultadas/atualizadas pela API, e as
demais tabelas do sistema permanecem intactas. Notícias usam GUID como ID,
`texto` como conteúdo, `verdadeiro_ia` como classificação da IA e `verdadeiro_final`/`verificado` para a revisão
humana. A categoria é persistida em `Noticia.categoria_id`, vinculada a `Categoria.categoria_id`. No fluxo do
webhook/chatbot, a IA escolhe somente entre os nomes retornados de `Categoria`; se não houver categoria cadastrada
ou nenhuma corresponder à resposta da IA, a notícia fica sem categoria. O cadastro manual permite selecionar uma
categoria existente, e `GET /api/categoria` fornece as opções ao Client. Usuários usam GUID como ID, `nome_completo`,
`email`, `senha` e os demais campos da tabela Azure; o login
recebe o email, normalizado sem diferenciar maiúsculas de minúsculas.

O arquivo `appsettings.json` usa um SQLite de teste separado (`fakenews-azure-test.db`), criado automaticamente
com as tabelas e colunas consumidas pela API, incluindo `Categoria`. Para testar a categorização localmente, insira
categorias na tabela SQLite `Categoria`. O banco anterior `fakenews.db` não é apagado nem migrado.

Para apontar a API para o Azure SQL, configure no ambiente:

```text
DatabaseProvider=SqlServer
ConnectionStrings__DefaultConnection=Server=tcp:<servidor>.database.windows.net,1433;Initial Catalog=<banco>;Persist Security Info=False;User ID=<usuario>;Password=<senha>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

No PowerShell, use `$env:DatabaseProvider` e `$env:ConnectionStrings__DefaultConnection`. No Cloud Run, configure
essas variáveis pela integração com Secret Manager; não grave a connection string no repositório. O banco Azure
precisa permitir a conexão de saída da aplicação. Para desenvolvimento, confirme primeiro as alterações no SQLite
de teste; para produção, o provedor SQL Server apenas conecta ao esquema existente e não executa migrations ou
cria/altera tabelas automaticamente.

Como o worker atual chama o endpoint interno da própria API, configure também `Urls__ApiUrl=http://localhost:8080/api/`
no Cloud Run, correspondente à porta exposta pelo Dockerfile.

As migrations antigas do repositório foram geradas para PostgreSQL e não devem ser aplicadas ao Azure SQL. O
esquema do arquivo exportado não contém uma coluna de data de cadastro da notícia; por isso, a API não persiste
`DataCadastro` para notícias.

**Ainda não está pronta para operação confiável no Cloud Run:** fila e deduplicação do webhook continuam em memória,
e são perdidas em reinícios/escala para múltiplas instâncias. Antes da publicação, devem ser persistidas no banco
ou movidas para um serviço de fila durável.

### Seleção de provedores de IA

A ordem do provedor principal e do fallback é salva na tabela `ConfiguracaoIA` do banco compartilhado e consultada
para cada análise. A API cria essa tabela se ainda não existir; a identidade SQL configurada precisa ter permissão
para criá-la na primeira inicialização. Para alteração manual, a tabela contém um único registro (`Id = 1`).

O endpoint `PUT /api/configuracao-ia` exige `AI_CONFIG_KEY` configurada **somente na API**. O administrador informa
essa chave na tela do Client ao salvar; ela não deve ser embutida no aplicativo nem armazenada em `appsettings.json`.
Use um valor aleatório forte, restrinja o acesso à tela de configuração a administradores e use HTTPS fora do
desenvolvimento local. Não exponha a chave em logs ou capturas de tela.

## Deploy na VPS Hostinger com GitHub Actions

O deploy atual usa o workflow `.github/workflows/deploy-hostinger.yml`, executado quando há push para `main`, e a
Action `hostinger/deploy-on-vps@v2`. O workflow envia o `docker-compose.yml` da raiz para o Docker Manager da VPS.
Um resultado bem-sucedido no GitHub confirma que a solicitação de deploy foi aceita pela Hostinger; confirme a
construção e o estado dos containers no Docker Manager e consulte os logs do projeto quando necessário.

O Compose constrói a API usando `InstaFakeAnalyzer/Dockerfile`. A aplicação escuta na porta `8080` dentro da rede
Docker, sem publicar essa porta diretamente no host. O Traefik recebe tráfego público nas portas `80` e `443` e
encaminha as requisições HTTPS para a porta `8080` da API. Assim, o endpoint externo é servido pelo domínio, não
pela porta `8081` usada antes do Traefik.

### DuckDNS, DNS e HTTPS

O domínio configurado nas labels do Traefik é `insta-fake-analyzer.duckdns.org`; o registro DuckDNS deve apontar
para o IPv4 público atual da VPS (`189.12.111.75`, conforme a configuração atual). Se o IP público mudar, atualize
o registro DuckDNS antes de esperar que o domínio e a emissão/renovação do certificado funcionem. Confirme a
resolução DNS antes do primeiro deploy.

O Traefik usa o desafio HTTP do Let's Encrypt: a porta TCP `80` precisa estar acessível publicamente para emitir e
renovar certificados, e a porta TCP `443` precisa estar liberada para servir HTTPS. Essas portas também precisam
estar livres no host; serviços que já ocupam `8000` ou `8080` não conflitam com esse Compose, mas qualquer serviço
que já use `80` ou `443` conflitará. O e-mail ACME configurado no Compose deve ser válido.

O Traefik grava os dados ACME em `/letsencrypt/acme.json`, montado no volume Docker nomeado
`instafakeanalyzer_letsencrypt`. O volume sobrevive à recriação dos containers, desde que não seja removido. Não
execute `docker compose down -v` nem exclua o volume ao atualizar o projeto. Mantenha um backup protegido desse
volume; ele contém dados privados de certificados. O Traefik também recebe acesso somente de leitura ao socket
Docker para descobrir os containers e suas labels; esse socket é altamente privilegiado, então proteja o acesso à
VPS e ao Docker Manager.

Depois que o DNS estiver apontando para a VPS e o certificado tiver sido emitido, a API fica disponível em
`https://insta-fake-analyzer.duckdns.org`. Exemplos:

- Lista de categorias: `https://insta-fake-analyzer.duckdns.org/api/categoria`
- Callback do webhook do Instagram/Meta: `https://insta-fake-analyzer.duckdns.org/api/webhook/instagram`

Configure no painel da Meta o callback HTTPS acima e o mesmo token de verificação que foi definido em
`Facebook__VerifyToken`. A API usa `Urls__ApiUrl=http://localhost:8080/api/` para a chamada interna do worker ao
endpoint de análise; não altere para o domínio público, pois essa chamada ocorre dentro do container.

### Secrets e variáveis do GitHub

Em **Settings → Secrets and variables → Actions**, crie os itens abaixo. Use secrets para credenciais e connection
strings; o workflow atual espera estes nomes (os nomes de secrets no GitHub são escritos em maiúsculas):

| Tipo | Nome | Uso |
|---|---|---|
| Secret | `HOSTINGER_API_KEY` | Autoriza a Action a solicitar o deploy na Hostinger |
| Variable | `HOSTINGER_VM_ID` | ID numérico da VPS |
| Variable | `DATABASEPROVIDER` | Provedor do EF Core; use `SqlServer` para Azure SQL |
| Secret | `CONNECTIONSTRINGS__DEFAULTCONNECTION` | Connection string completa do banco |
| Secret | `AI__GEMINI__APIKEY` | Chave do Gemini |
| Secret | `AI__DEEPSEEK__APIKEY` | Chave do DeepSeek/OpenRouter |
| Secret | `AI__RESEARCH__APIKEY` | Chave da Brave Search API |
| Secret | `FACEBOOK__ACCESSTOKEN` | Token de acesso usado para responder no Instagram |
| Secret | `FACEBOOK__VERIFYTOKEN` | Token de verificação do webhook configurado também na Meta |
| Secret | `AI_CONFIG_KEY` | Chave administrativa do endpoint de configuração de IA |

O workflow injeta esses valores como variáveis do container. Não coloque credenciais no Compose, no workflow ou em
arquivos versionados. Para a conexão Azure SQL por autenticação SQL, use uma conta exclusiva da aplicação, com
permissões mínimas, e uma connection string com criptografia habilitada. Autorize no firewall do Azure SQL o IP de
saída da VPS. A conexão pode falhar se a rede/firewall ou o serviço Azure estiver temporariamente indisponível;
verifique os logs do container se a API reiniciar.

### Limitações operacionais do webhook

A fila de mensagens e a deduplicação do Instagram são mantidas na memória do processo, não no volume ACME. Portanto,
mensagens pendentes e IDs deduplicados podem se perder ao recriar ou reiniciar o container; isso não é corrigido
pela persistência do volume do Traefik. A Action informa que a solicitação foi aceita, mas o estado final da API
deve ser conferido no Docker Manager e testando os endpoints HTTPS acima.