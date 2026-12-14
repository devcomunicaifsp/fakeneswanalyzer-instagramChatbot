# Histórico de alterações

Registro consolidado a partir dos commits presentes no histórico Git e das validações/deploys relatados nesta
conversa. As datas dos commits seguem o histórico do repositório; as observações operacionais estão identificadas
separadamente e não representam commits.

## 2026-12-08 — Deploy na VPS e documentação

### API e infraestrutura

- Adicionado `docker-compose.yml` para construir e executar a API na VPS Hostinger.
- Configurado deploy por GitHub Actions com `hostinger/deploy-on-vps@v2`, usando variáveis e secrets do repositório.
- Corrigidos os nomes das variáveis de ambiente usados pelo Compose para corresponder aos enviados pelo workflow.
- Adicionado Traefik como proxy reverso, com HTTPS via Let's Encrypt, roteamento para a API e volume Docker persistente para os dados ACME.
- Configurado o domínio DuckDNS `insta-fake-analyzer.duckdns.org`, associado ao IP da VPS `189.12.111.75`.

### Client WPF

- Atualizada a URL padrão da API para `https://insta-fake-analyzer.duckdns.org/api/`.
- Atualizadas as telas WPF para acomodar diferentes tamanhos de janela.
- Melhorada a apresentação tabular da fila de notícias na tela de verificação.
- Atualizado o README do Client para documentar a configuração da API remota/local, execução, publicação, login, categorias e segurança das chaves.

### Documentação

- Atualizado o README da API para refletir o deploy Hostinger, DuckDNS, Traefik, configuração de secrets e limites operacionais do webhook.

### Validação operacional relatada

- O workflow do GitHub Actions concluiu e a Hostinger aceitou a solicitação de deploy.
- O container foi observado em execução e o endpoint HTTPS/externo `GET /api/categoria` retornou categorias do banco.
- Os logs do container registraram um timeout transitório de conexão com Azure SQL seguido de inicialização bem-sucedida.

## 2026-12-06 — Integração com o banco remoto e revisão do Client

### API

- Alinhados modelos, DTOs, controladores e mapeamentos do Entity Framework ao esquema SQL Server/Azure SQL, incluindo notícias, usuários, categorias e configuração de IA.
- Integrada a seleção de provedor principal e reserva com persistência na tabela `ConfiguracaoIA`.
- Alinhados login e cadastro ao usuário da aplicação no banco, com autenticação por e-mail e senha.
- Adicionado endpoint de categorias; análises e cadastro de notícias passaram a aceitar/retornar categoria, associando somente categorias existentes.
- Mantida a possibilidade de usar SQLite local para testes e o banco remoto conforme o provider configurado.

### Client WPF

- Integrado ao contrato atualizado da API para usuários, notícias, categorias e configuração dos provedores de IA.
- Adicionados modelo e serviço de categorias, seleção opcional de categoria no cadastro e exibição da categoria retornada pela análise.
- Corrigidos namespaces usados pelo cadastro de notícias e utilitário de hash.

## 2026-12-02 — Banco local compatível com o esquema Azure

### API

- Adaptado o banco SQLite de teste para espelhar as tabelas e colunas necessárias do esquema Azure, facilitando testes locais sem alterar o banco remoto.
- Ajustados modelos e operações de notícia e usuário para o esquema compartilhado.

### Client WPF

- Atualizados modelos e chamadas de notícias para trabalhar com identificadores GUID e o contrato da API.

## 2026-11-11 — Pesquisa externa e failover de IA

### API

- Adicionado serviço de pesquisa externa usando Brave Search, com trechos e fontes fornecidos aos analisadores.
- Introduzida a estratégia de failover entre provedores de IA, com tratamento de indisponibilidade, timeout e respostas inválidas.
- Adicionadas instruções para evitar afirmar verificação factual quando a pesquisa externa não fornece fontes utilizáveis.

## 2026-10-27 a 2026-10-29 — Webhook e analisadores

### API

- Atualizados os fluxos do webhook do Instagram, análise de notícias, usuários e persistência.
- Adicionado Gemini como provedor de análise e suporte a alternância/fallback entre provedores.
- Adicionadas fila em segundo plano e deduplicação de eventos do Instagram em memória.
- Mantidos analisadores para outros provedores/modelos usados pelo projeto.

## Notas de operação

- A API e o Client WPF são aplicações separadas: o Client chama a API por HTTP e não acessa o Azure SQL diretamente.
- O endpoint do webhook configurado para a VPS é `https://insta-fake-analyzer.duckdns.org/api/webhook/instagram`.
- A fila e a deduplicação do webhook continuam em memória; reiniciar/recriar o container pode perder mensagens pendentes e o histórico de deduplicação.
- A confirmação da Action indica que a Hostinger aceitou o deploy; o estado final deve ser verificado no Docker Manager e por requisições à API.
