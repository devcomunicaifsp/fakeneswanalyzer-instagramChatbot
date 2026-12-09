# InstaFakeAnalyzer Client

Aplicativo desktop WPF em C#/.NET 9 para interagir com a API InstaFakeAnalyzer. O Client não acessa o banco
diretamente: suas operações de notícias, categorias, usuários e configuração de IA são enviadas à API por HTTP.

## Funcionalidades

- Login e cadastro de usuários da aplicação.
- Consulta, cadastro e revisão manual de notícias.
- Análise de conteúdo pelo chatbot, com exibição da resposta e categoria retornada pela API.
- Seleção opcional de categoria ao cadastrar notícia.
- Consulta e alteração dos provedores principal e reserva de IA.

## Requisitos

- Windows compatível com .NET 9 Desktop.
- API InstaFakeAnalyzer em execução e acessível pela rede.

## Configurar a URL da API

A URL base fica em `appsettings.json`, copiado para a pasta de saída/publicação do Client. A configuração atual
aponta para a VPS:

```json
"Urls": {
  "ApiUrl": "https://insta-fake-analyzer.duckdns.org/api/"
}
```

Mantenha a barra final, pois o Client acrescenta rotas relativas como `noticia`, `categoria` e `usuario/login`.
Para desenvolvimento com a API local, use a porta em que ela estiver escutando, por exemplo:

```json
"Urls": {
  "ApiUrl": "http://localhost:5170/api/"
}
```

`localhost` sempre se refere ao computador onde o Client está sendo executado. Para usuários em outros
computadores, configure uma URL HTTPS acessível publicamente ou na rede local. O Client não alterna
automaticamente entre a API remota e local; para trocar o destino, altere a URL e publique/execute a configuração
atualizada.

## Executar e publicar

Abra `InstaFakeAnalyzerClientServer.sln` no Visual Studio ou execute os comandos na pasta deste projeto:

```powershell
dotnet restore
dotnet run
```

Para publicar uma versão Windows:

```powershell
dotnet publish -c Release
```

Distribua a saída de publicação junto com `appsettings.json`, verificando que `Urls:ApiUrl` aponta para a API
correta. Não inclua nesse arquivo senhas, tokens ou chaves de serviços.

## Login e configuração de IA

O login usa o e-mail e a senha de um usuário da aplicação armazenado no banco conectado à API selecionada. O WPF
não usa a conta Microsoft/Entra para autenticar o usuário e não conecta diretamente ao Azure SQL.

A configuração do provedor principal/reserva é persistida pela API. Ao salvar a seleção, a tela solicita a chave
administrativa `AI_CONFIG_KEY`, que deve corresponder ao secret configurado somente no servidor. Não grave essa
chave no `appsettings.json`, no código ou em arquivos distribuídos com o Client.

As chaves dos provedores de IA, Brave Search e Instagram são usadas pela API e devem permanecer configuradas no
servidor, nunca no WPF.

## Dependência da API

Sem conexão com a API, as operações do Client não ficam disponíveis. Em particular, alterações e análises não
devem ser repetidas automaticamente em outro servidor após uma falha de rede: a API remota pode ter concluído uma
operação mesmo que a resposta não tenha chegado ao Client.

Consulte [`InstaFakeAnalyzer/README.md`](../InstaFakeAnalyzer/README.md) para instruções de execução da API, banco,
provedores de IA, webhook do Instagram e deploy na VPS.
