# SAEA — Sistema de Alocação de Espaço Acadêmico

[![CI](https://github.com/davidOdahcam/saea/actions/workflows/ci.yml/badge.svg)](https://github.com/davidOdahcam/saea/actions/workflows/ci.yml)

Sistema web para reservar as salas e as mesas da Biblioteca Central da
Universidade Federal Rural do Rio de Janeiro (UFRRJ), escolhendo o espaço
diretamente sobre a planta baixa dos pavimentos. Trabalho de Conclusão de Curso
de Sistemas de Informação.

## Destaques

- **Mapa interativo.** As plantas da biblioteca, cedidas pela COPEA em CAD,
  foram redesenhadas no Adobe Illustrator e convertidas em SVG por scripts
  próprios. Cada sala e cada mesa é um elemento identificado, pintado conforme
  a disponibilidade no horário escolhido.
- **Fluxo completo de reserva.** O membro escolhe o horário e o espaço, o
  gestor do edifício aprova ou rejeita o pedido, e a presença é confirmada pelo
  QR Code afixado no local. Limites, prazos, não comparecimento e suspensão são
  aplicados pela API.
- **Gestão da biblioteca.** Fila de aprovação com decisão em lote, bloqueios de
  edifício, sala ou mesa com tratamento das reservas afetadas, QR Codes para
  impressão e gestão de usuários.
- **Avisos por e-mail.** Decisões, lembrete antes do início e recuperação de
  senha, com envio resiliente a falhas do servidor de e-mail.
- **Acessível, com Libras.** Botão do VLibras, do governo federal, em todas as
  páginas; atalhos de teclado e página de acessibilidade do eMAG; reserva
  possível só com o teclado ou com leitor de tela; WCAG 2.1 AA conferida com o
  axe, sem nenhuma violação.
- **Qualidade verificada.** 852 testes automatizados e 7 ponta a ponta;
  nenhuma reserva dupla, mesmo com pedidos simultâneos; telas a partir de
  320 px de largura.

## Funcionalidades

| Papel             | O que faz                                                                                                                  |
| ----------------- | -------------------------------------------------------------------------------------------------------------------------- |
| **Membro**        | Consulta a disponibilidade na planta ou na lista, solicita, acompanha e cancela reservas e faz o *check-in* pelo QR Code. |
| **Gestor**        | No edifício a que está vinculado, aprova, rejeita e revoga reservas, bloqueia espaços e imprime os QR Codes de *check-in*. |
| **Administrador** | Tudo o que o gestor faz, em todos os edifícios, mais a gestão das contas de usuário (inclusive o edifício de cada gestor).  |
| **Visitante**     | Cria a própria conta (como membro), entra, recupera a senha por e-mail e consulta a página de acessibilidade.               |

## Como executar

Para o ambiente completo, basta o Docker com o Docker Compose. Para o
desenvolvimento local, são necessários também o SDK do .NET 10, o Node.js 22 e,
para as plantas, o Python 3.

1. Clone o repositório e entre na pasta:

   ```bash
   git clone https://github.com/davidOdahcam/saea.git
   cd saea
   ```

2. Crie o `.env` com segredos aleatórios (senha do banco e chave JWT):

   ```bash
   bash scripts/create-env.sh
   ```

3. Suba o ambiente completo (banco, API, carga inicial, caixa de e-mails e
   site):

   ```bash
   docker compose up --build
   ```

4. Acesse `http://localhost:8080` com um dos usuários de teste. Os e-mails
   enviados pelo sistema aparecem em `http://localhost:8025`.

| Papel         | E-mail                 | Senha        |
| ------------- | ---------------------- | ------------ |
| Administrador | `admin@saea.ufrrj.br`  | `Admin@123`  |
| Gestor        | `gestor@saea.ufrrj.br` | `Gestor@123` |
| Membro        | `aluno@saea.ufrrj.br`  | `Aluno@123`  |

A gestora de teste atua na Biblioteca Central, o único edifício carregado.
Esses usuários existem só para desenvolvimento: troque as senhas antes de
expor o sistema fora da máquina local. As demais variáveis do `.env` (portas,
endereço do site usado nos e-mails e servidor SMTP real) estão descritas no
[`.env.example`](.env.example).

### Desenvolvimento local

1. Crie o `.env` (passo 2 acima) e suba só o banco e a caixa de e-mails, nas
   portas 1435 e 1025 do host:

   ```bash
   docker compose up -d database mail
   ```

2. Configure os segredos de usuário da API, que ficam fora do repositório:

   ```bash
   cd saea-api
   dotnet user-secrets set "ConnectionStrings:SaeaDb" "Server=localhost,1435;Database=Saea;User Id=sa;Password=<senha do .env>;TrustServerCertificate=True" --project src/Saea.Api
   dotnet user-secrets set "Jwt:Secret" "<chave aleatória com pelo menos 32 caracteres>" --project src/Saea.Api
   ```

3. Rode a API e, em outro terminal, o site:

   ```bash
   # API, em http://localhost:5080 (documentação interativa em /scalar)
   cd saea-api
   dotnet run --project src/Saea.Api

   # Site, em http://localhost:4200, que encaminha /api para a API
   cd saea-site
   npm ci
   npm start
   ```

4. Com a API iniciada uma vez, o que aplica as *migrations*, carregue os dados
   iniciais a partir da raiz do repositório:

   ```bash
   docker compose run --rm --no-deps seed
   ```

Fora do Docker, os e-mails vão para o Mailpit em `localhost:1025` e podem ser
lidos em `http://localhost:8025`. Para usar um servidor SMTP real, configure a
seção `Email` do `appsettings.json` e guarde o usuário e a senha nos segredos de
usuário (`Email:Username` e `Email:Password`).

Para criar uma *migration*:

```bash
cd saea-api
dotnet tool restore
dotnet ef migrations add NomeDaMigration --project src/Saea.Infra --startup-project src/Saea.Infra --output-dir Persistence/Migrations
```

### Testes

```bash
# Na pasta saea-api: domínio, aplicação e integração (a integração precisa do Docker)
dotnet test saea-api.slnx

# Na pasta saea-site: unidade e, com o ambiente Docker no ar, ponta a ponta
npx ng test --watch=false
npx playwright install chromium   # uma vez
npm run e2e

# Na raiz: confere as plantas contra a carga inicial
python scripts/validate-floor-plans.py
```

A [integração contínua](.github/workflows/ci.yml), no GitHub Actions, executa a
cada envio a verificação de estilo, o build e os testes da API e do site. Ela
falha se a cobertura ficar abaixo das metas: 80% das linhas do domínio da API e,
no site, 90% das instruções e das linhas, 85% dos ramos e 80% das funções.

Os testes ponta a ponta percorrem o site num navegador real e conferem, em cada
tela, as regras WCAG 2.1 A e AA com o axe. Eles ficam fora da integração
contínua porque dependem do ambiente completo no ar. Por padrão, usam o site em
`http://localhost:8080` e a caixa do Mailpit em `http://localhost:8025`;
`E2E_BASE_URL` e `E2E_MAIL_URL` mudam esses endereços, e `E2E_CHANNEL=msedge`
usa um navegador já instalado.

### Plantas

As plantas publicadas em `saea-site/public/floors/` são geradas a partir dos SVG
exportados do Illustrator, guardados em `scripts/floor-plans/source/`:

```bash
cd scripts/floor-plans
npm ci
npm run build                            # normaliza, otimiza e publica em saea-site/public/floors
cd ../..
python scripts/validate-floor-plans.py   # confere as plantas contra a carga inicial
```

## Estrutura do repositório

| Caminho                           | Conteúdo                                                                                          |
| --------------------------------- | ------------------------------------------------------------------------------------------------- |
| `saea-api/`                       | API REST em ASP.NET Core (.NET 10), em Clean Architecture, com os testes em `tests/`.             |
| `saea-site/`                      | Site em Angular 21 com PrimeNG, com os testes ponta a ponta em `e2e/`.                            |
| `saea-site/public/floors/`        | Plantas publicadas (`bcp01.svg`, `bcp02.svg`), geradas pelos scripts das plantas.                 |
| `scripts/floor-plans/`            | SVG exportados do Illustrator (`source/`) e os scripts que os normalizam e otimizam.              |
| `scripts/sql/`                    | Carga inicial do banco: usuários de teste, a Biblioteca Central e as salas e mesas de cada andar. |
| `scripts/validate-floor-plans.py` | Conferência entre a carga inicial e as plantas.                                                   |
| `scripts/create-env.sh`           | Cria o `.env` com segredos aleatórios.                                                            |
| `compose.yml`                     | Ambiente completo em Docker: banco, caixa de e-mails, API, carga inicial e site.                  |
| `.github/workflows/ci.yml`        | Integração contínua: estilo, build e testes da API e do site.                                     |
| `LICENSE`                         | Licença MIT.                                                                                      |

## Tecnologias

- **API:** .NET 10, ASP.NET Core, Entity Framework Core, FluentValidation,
  Mapster, MailKit e JWT.
- **Banco de dados:** SQL Server 2022.
- **Site:** Angular 21, PrimeNG (template Sakai), Tailwind CSS, TypeScript e
  VLibras.
- **Plantas:** Adobe Illustrator, Node.js (`@xmldom/xmldom` e SVGO) e Python.
- **Testes:** xUnit, Testcontainers, Vitest, Playwright e axe-core.
- **Infraestrutura:** Docker Compose, Nginx, Mailpit e GitHub Actions.

## Autoria

Desenvolvido por David dos Santos Machado, sob orientação do Prof. D.Sc.
Marcelo Dib Cruz, como Trabalho de Conclusão de Curso de Sistemas de Informação
da Universidade Federal Rural do Rio de Janeiro, em Seropédica.

## Licença

O código é distribuído sob a [licença MIT](LICENSE). A marca da UFRRJ e os
desenhos originais das plantas, cedidos pela COPEA, pertencem à universidade.
