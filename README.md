# Sistema Gerenciador de Papelaria

Projeto da Atividade Final da disciplina de **Programação Visual**. É um sistema desktop feito em C# (Windows Forms) com banco de dados MySQL, pensado para o dia a dia de uma papelaria.

**Aluno:** Gabriel Theodoro de Araujo
**RA:** 924110169

---

## Sobre o sistema

A ideia foi criar um sistema que uma papelaria de verdade poderia usar no balcão e no estoque. Ela vende material escolar, itens de escritório e de informática, livros, cartuchos e afins, e precisa saber o que tem na prateleira, o que vendeu e o que precisa comprar.

No sistema dá para:

- cadastrar clientes, produtos, categorias, fornecedores e usuários;
- controlar o estoque, com entradas, saídas e o histórico de cada movimentação;
- fazer vendas: o total é calculado sozinho, as promoções são aplicadas automaticamente e o estoque baixa na hora;
- fazer pedidos de compra para os fornecedores e, quando a mercadoria chega, dar entrada no estoque com um clique;
- acompanhar tudo pelo dashboard, que mostra o faturamento, um gráfico dos últimos 7 dias e os produtos que estão acabando;
- tirar o relatório de vendas e exportar para Excel ou PDF;
- definir o que cada usuário pode acessar (administrador, vendedor ou estoquista) e consultar a auditoria do que foi feito no sistema.

## Objetivo

O objetivo foi colocar em prática o que vimos na disciplina: modelagem do banco (MER e modelo físico), MySQL, Windows Forms, CRUDs, relacionamentos entre tabelas (incluindo N:N), orientação a objetos, separação em camadas com DAO e integração entre a aplicação e o banco.

## Tecnologias

- **C# com .NET 8** e **Windows Forms** na interface
- **MySQL 8** no banco de dados
- **MySql.Data** (pacote NuGet) para a conexão entre o C# e o MySQL
- **Visual Studio 2022** e **MySQL Workbench** no desenvolvimento
- **Git e GitHub** no versionamento

---

## Banco de dados

O banco se chama `papelaria` e tem 15 tabelas. A atividade pedia pelo menos 3 relacionamentos N:N, e o projeto tem 4:

| Relacionamento | Tabela que liga os dois | O que ela guarda |
|---|---|---|
| Venda e Produto | `itens_venda` | quantidade, preço, desconto e subtotal de cada item |
| Pedido de compra e Produto | `itens_pedido_compra` | quantidade e custo de cada item |
| Promoção e Produto | `promocoes_produtos` | quais produtos estão em cada promoção |
| Fornecedor e Produto | `fornecedores_produtos` | preço de custo e prazo de entrega de cada fornecedor |

As outras tabelas são `usuarios`, `clientes`, `categorias`, `fornecedores`, `produtos`, `estoque`, `movimentacoes_estoque`, `vendas`, `pedidos_compra`, `promocoes` e `auditoria`. Também criei a view `vw_estoque_baixo`, que facilita a consulta dos produtos abaixo do estoque mínimo.

### MER
![MER](docs/mer.png)

### Modelo físico
![Modelo físico](docs/modelo_fisico.png)

O documento completo, com os dois diagramas, o dicionário de dados e as decisões de modelagem, está em [`docs/Modelagem_Papelaria.pdf`](docs/Modelagem_Papelaria.pdf).

### Algumas decisões que tomei

- **Normalizei até a 3ª forma normal.** Cada tabela cuida de um assunto só. Por exemplo, os itens da venda ficam numa tabela separada em vez de repetir colunas na venda.
- **Guardei o preço do momento da venda no item.** Assim, se o preço do produto mudar depois, as vendas antigas continuam com o valor certo.
- **Separei o estoque do produto.** O saldo fica na tabela `estoque` e toda alteração gera um registro em `movimentacoes_estoque`, então dá para saber quem mexeu, quando e por quê.
- **Usei transações nas operações mais importantes.** Na venda, o sistema confere o estoque de cada item, grava tudo e dá baixa. Se der erro no meio do caminho, nada é salvo pela metade.
- **Coloquei regras direto no banco.** São chaves primárias e estrangeiras, campos únicos (CPF, CNPJ, código do produto e login) e checagens que impedem preço ou quantidade negativa.
- **Cuidei da segurança.** As senhas são salvas criptografadas (hash SHA-256) e todos os comandos SQL usam parâmetros, o que evita SQL Injection.

---

## Funcionalidades pedidas na atividade

| Requisito | Tela |
|---|---|
| Login | `FrmLogin` |
| Cadastro de clientes, produtos, fornecedores, categorias e usuários | `FrmClientes`, `FrmProdutos`, `FrmFornecedores`, `FrmCategorias`, `FrmUsuarios` |
| Controle e movimentação de estoque | `FrmEstoque` |
| Venda com cálculo automático do total | `FrmVenda` |
| Baixa automática no estoque | feita pelo `VendaDAO` ao finalizar a venda |
| Pesquisa e filtro por categoria | barra de pesquisa das telas de cadastro |
| Produtos com estoque baixo | `FrmEstoque`, `FrmProdutos` e Dashboard |
| Histórico e relatório de vendas | `FrmHistoricoVendas` |
| Tela principal | `FrmPrincipal` |

Também implementei alguns extras: dashboard com gráfico, permissões por tipo de usuário, exportação para Excel e PDF, promoções, pedidos de compra e auditoria.

---

## Organização do projeto

```
Papelaria/
├── Papelaria.sln              (abre o projeto no Visual Studio)
├── README.md
├── database/
│   └── papelaria.sql          (cria o banco e os dados de teste)
├── docs/
│   ├── Modelagem_Papelaria.pdf
│   ├── mer.png
│   └── modelo_fisico.png
├── screenshots/
└── src/Papelaria/
    ├── Conexao/   classe de conexão com o banco
    ├── Models/    classes das entidades (Cliente, Produto, Venda...)
    ├── DAO/       acesso ao banco de cada entidade
    ├── Forms/     telas do sistema
    └── Util/      validações, sessão do usuário, exportação e tema visual
```

---

## Como instalar e rodar

### 1. O que precisa ter instalado

- **Visual Studio 2022** (a versão Community é gratuita). Na instalação, marque **"Desenvolvimento para desktop com .NET"**.
- **MySQL Server 8** e **MySQL Workbench**. Guarde a senha do usuário `root` que você criar na instalação.

### 2. Criar o banco

1. Abra o MySQL Workbench e conecte no servidor local.
2. Vá em **File → Open SQL Script** e abra o arquivo `database/papelaria.sql`.
3. Clique no raio (⚡) para executar.
4. Em **Schemas**, clique com o botão direito e escolha **Refresh All**. O banco `papelaria` vai aparecer.

### 3. Rodar o sistema

1. Abra o `Papelaria.sln` no Visual Studio.
2. No arquivo `src/Papelaria/Conexao/ConexaoBD.cs`, coloque a senha do seu MySQL depois de `Pwd=`:
   ```csharp
   "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=SUA_SENHA;Charset=utf8mb4;"
   ```
3. Espere o Visual Studio baixar o pacote do MySQL (aparece "Restaurando pacotes" lá embaixo).
4. Aperte **F5**.

### Usuários para teste

| Usuário | Senha | O que acessa |
|---|---|---|
| `admin` | `admin123` | tudo |
| `mariana` | `venda123` | vendas, relatórios e clientes |
| `carlos` | `estoque123` | produtos, categorias, fornecedores, estoque e compras |

---

## Telas do sistema

| Login | Dashboard |
|---|---|
| ![Login](screenshots/01_login.png) | ![Dashboard](screenshots/02_dashboard.png) |

| Nova venda | Produtos |
|---|---|
| ![Venda](screenshots/03_venda.png) | ![Produtos](screenshots/04_produtos.png) |

| Estoque | Relatório de vendas |
|---|---|
| ![Estoque](screenshots/05_estoque.png) | ![Relatório](screenshots/06_relatorio.png) |

---

## Se der algum problema

- **Não conecta no MySQL:** confira se o serviço **MySQL80** está ligado (Win + R → `services.msc`).
- **Erro de usuário ou senha do MySQL:** a senha no `ConexaoBD.cs` está diferente da senha do Workbench.
- **"O banco papelaria não existe":** falta rodar o `database/papelaria.sql`.
- **Erro com o MySql.Data:** clique com o botão direito na solução e escolha **Restaurar Pacotes NuGet**.
