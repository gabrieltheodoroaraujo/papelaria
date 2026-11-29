-- =====================================================================
--  SISTEMA GERENCIADOR DE PAPELARIA - Script completo do banco MySQL
--  Disciplina: Programação Visual - Atividade Final
--  Compatível com MySQL 8.0+
--  Execute este arquivo inteiro no MySQL Workbench (raio ⚡) ou via:
--      mysql -u root -p < papelaria.sql
-- =====================================================================

DROP DATABASE IF EXISTS papelaria;
CREATE DATABASE papelaria
    DEFAULT CHARACTER SET utf8mb4
    DEFAULT COLLATE utf8mb4_unicode_ci;
USE papelaria;

-- ---------------------------------------------------------------------
-- 1. USUARIOS - quem acessa o sistema (login + controle de permissão)
-- ---------------------------------------------------------------------
CREATE TABLE usuarios (
    id            INT           NOT NULL AUTO_INCREMENT,
    nome          VARCHAR(100)  NOT NULL,
    login         VARCHAR(50)   NOT NULL,
    senha_hash    CHAR(64)      NOT NULL COMMENT 'SHA-256 em hexadecimal',
    perfil        ENUM('ADMIN','VENDEDOR','ESTOQUISTA') NOT NULL DEFAULT 'VENDEDOR',
    ativo         TINYINT(1)    NOT NULL DEFAULT 1,
    criado_em     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_usuarios PRIMARY KEY (id),
    CONSTRAINT uq_usuarios_login UNIQUE (login)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 2. CLIENTES
-- ---------------------------------------------------------------------
CREATE TABLE clientes (
    id            INT           NOT NULL AUTO_INCREMENT,
    nome          VARCHAR(100)  NOT NULL,
    cpf           CHAR(11)      NOT NULL COMMENT 'somente números',
    email         VARCHAR(100)  NULL,
    telefone      VARCHAR(20)   NULL,
    endereco      VARCHAR(200)  NULL,
    criado_em     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_clientes PRIMARY KEY (id),
    CONSTRAINT uq_clientes_cpf UNIQUE (cpf)
) ENGINE=InnoDB;

CREATE INDEX ix_clientes_nome ON clientes (nome);

-- ---------------------------------------------------------------------
-- 3. CATEGORIAS
-- ---------------------------------------------------------------------
CREATE TABLE categorias (
    id            INT           NOT NULL AUTO_INCREMENT,
    nome          VARCHAR(60)   NOT NULL,
    descricao     VARCHAR(200)  NULL,
    CONSTRAINT pk_categorias PRIMARY KEY (id),
    CONSTRAINT uq_categorias_nome UNIQUE (nome)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 4. FORNECEDORES
-- ---------------------------------------------------------------------
CREATE TABLE fornecedores (
    id            INT           NOT NULL AUTO_INCREMENT,
    razao_social  VARCHAR(120)  NOT NULL,
    cnpj          CHAR(14)      NOT NULL COMMENT 'somente números',
    email         VARCHAR(100)  NULL,
    telefone      VARCHAR(20)   NULL,
    contato       VARCHAR(80)   NULL,
    CONSTRAINT pk_fornecedores PRIMARY KEY (id),
    CONSTRAINT uq_fornecedores_cnpj UNIQUE (cnpj)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 5. PRODUTOS
-- ---------------------------------------------------------------------
CREATE TABLE produtos (
    id              INT            NOT NULL AUTO_INCREMENT,
    codigo          VARCHAR(30)    NOT NULL COMMENT 'código interno / código de barras',
    nome            VARCHAR(120)   NOT NULL,
    descricao       VARCHAR(255)   NULL,
    categoria_id    INT            NOT NULL,
    preco_custo     DECIMAL(10,2)  NOT NULL DEFAULT 0,
    preco_venda     DECIMAL(10,2)  NOT NULL,
    estoque_minimo  INT            NOT NULL DEFAULT 5,
    ativo           TINYINT(1)     NOT NULL DEFAULT 1,
    CONSTRAINT pk_produtos PRIMARY KEY (id),
    CONSTRAINT uq_produtos_codigo UNIQUE (codigo),
    CONSTRAINT fk_produtos_categoria FOREIGN KEY (categoria_id)
        REFERENCES categorias (id) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT ck_produtos_precos CHECK (preco_venda >= 0 AND preco_custo >= 0),
    CONSTRAINT ck_produtos_minimo CHECK (estoque_minimo >= 0)
) ENGINE=InnoDB;

CREATE INDEX ix_produtos_nome ON produtos (nome);

-- ---------------------------------------------------------------------
-- 6. ESTOQUE (1:1 com produtos) - saldo atual
-- ---------------------------------------------------------------------
CREATE TABLE estoque (
    produto_id     INT       NOT NULL,
    quantidade     INT       NOT NULL DEFAULT 0,
    atualizado_em  DATETIME  NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT pk_estoque PRIMARY KEY (produto_id),
    CONSTRAINT fk_estoque_produto FOREIGN KEY (produto_id)
        REFERENCES produtos (id) ON DELETE CASCADE,
    CONSTRAINT ck_estoque_qtd CHECK (quantidade >= 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 7. MOVIMENTACOES_ESTOQUE - histórico de entradas e saídas
-- ---------------------------------------------------------------------
CREATE TABLE movimentacoes_estoque (
    id           INT          NOT NULL AUTO_INCREMENT,
    produto_id   INT          NOT NULL,
    usuario_id   INT          NOT NULL,
    tipo         ENUM('ENTRADA','SAIDA') NOT NULL,
    quantidade   INT          NOT NULL,
    motivo       VARCHAR(150) NOT NULL,
    data_mov     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_movimentacoes PRIMARY KEY (id),
    CONSTRAINT fk_mov_produto FOREIGN KEY (produto_id) REFERENCES produtos (id),
    CONSTRAINT fk_mov_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id),
    CONSTRAINT ck_mov_qtd CHECK (quantidade > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 8. VENDAS
-- ---------------------------------------------------------------------
CREATE TABLE vendas (
    id               INT            NOT NULL AUTO_INCREMENT,
    cliente_id       INT            NULL COMMENT 'NULL = consumidor não identificado',
    usuario_id       INT            NOT NULL,
    data_venda       DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    subtotal         DECIMAL(10,2)  NOT NULL DEFAULT 0,
    desconto         DECIMAL(10,2)  NOT NULL DEFAULT 0,
    total            DECIMAL(10,2)  NOT NULL DEFAULT 0,
    forma_pagamento  ENUM('DINHEIRO','DEBITO','CREDITO','PIX') NOT NULL,
    CONSTRAINT pk_vendas PRIMARY KEY (id),
    CONSTRAINT fk_vendas_cliente FOREIGN KEY (cliente_id) REFERENCES clientes (id) ON DELETE SET NULL,
    CONSTRAINT fk_vendas_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id)
) ENGINE=InnoDB;

CREATE INDEX ix_vendas_data ON vendas (data_venda);

-- ---------------------------------------------------------------------
-- 9. ITENS_VENDA  (N:N  Venda <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_venda (
    venda_id        INT            NOT NULL,
    produto_id      INT            NOT NULL,
    quantidade      INT            NOT NULL,
    preco_unitario  DECIMAL(10,2)  NOT NULL,
    desconto        DECIMAL(10,2)  NOT NULL DEFAULT 0 COMMENT 'desconto total do item (promoção)',
    subtotal        DECIMAL(10,2)  NOT NULL,
    CONSTRAINT pk_itens_venda PRIMARY KEY (venda_id, produto_id),
    CONSTRAINT fk_itens_venda_venda FOREIGN KEY (venda_id) REFERENCES vendas (id) ON DELETE CASCADE,
    CONSTRAINT fk_itens_venda_produto FOREIGN KEY (produto_id) REFERENCES produtos (id),
    CONSTRAINT ck_itens_venda_qtd CHECK (quantidade > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 10. PEDIDOS_COMPRA
-- ---------------------------------------------------------------------
CREATE TABLE pedidos_compra (
    id              INT            NOT NULL AUTO_INCREMENT,
    fornecedor_id   INT            NOT NULL,
    usuario_id      INT            NOT NULL,
    data_pedido     DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_recebimento DATETIME      NULL,
    status          ENUM('ABERTO','RECEBIDO','CANCELADO') NOT NULL DEFAULT 'ABERTO',
    total           DECIMAL(10,2)  NOT NULL DEFAULT 0,
    CONSTRAINT pk_pedidos_compra PRIMARY KEY (id),
    CONSTRAINT fk_pedidos_fornecedor FOREIGN KEY (fornecedor_id) REFERENCES fornecedores (id),
    CONSTRAINT fk_pedidos_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 11. ITENS_PEDIDO_COMPRA  (N:N  Pedido de Compra <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_pedido_compra (
    pedido_id      INT            NOT NULL,
    produto_id     INT            NOT NULL,
    quantidade     INT            NOT NULL,
    custo_unitario DECIMAL(10,2)  NOT NULL,
    CONSTRAINT pk_itens_pedido PRIMARY KEY (pedido_id, produto_id),
    CONSTRAINT fk_itens_pedido_pedido FOREIGN KEY (pedido_id) REFERENCES pedidos_compra (id) ON DELETE CASCADE,
    CONSTRAINT fk_itens_pedido_produto FOREIGN KEY (produto_id) REFERENCES produtos (id),
    CONSTRAINT ck_itens_pedido_qtd CHECK (quantidade > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 12. PROMOCOES
-- ---------------------------------------------------------------------
CREATE TABLE promocoes (
    id                   INT           NOT NULL AUTO_INCREMENT,
    nome                 VARCHAR(100)  NOT NULL,
    desconto_percentual  DECIMAL(5,2)  NOT NULL,
    data_inicio          DATE          NOT NULL,
    data_fim             DATE          NOT NULL,
    ativo                TINYINT(1)    NOT NULL DEFAULT 1,
    CONSTRAINT pk_promocoes PRIMARY KEY (id),
    CONSTRAINT ck_promocoes_pct CHECK (desconto_percentual > 0 AND desconto_percentual <= 90),
    CONSTRAINT ck_promocoes_datas CHECK (data_fim >= data_inicio)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 13. PROMOCOES_PRODUTOS  (N:N  Promoção <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE promocoes_produtos (
    promocao_id  INT NOT NULL,
    produto_id   INT NOT NULL,
    CONSTRAINT pk_promocoes_produtos PRIMARY KEY (promocao_id, produto_id),
    CONSTRAINT fk_pp_promocao FOREIGN KEY (promocao_id) REFERENCES promocoes (id) ON DELETE CASCADE,
    CONSTRAINT fk_pp_produto  FOREIGN KEY (produto_id)  REFERENCES produtos (id)  ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 14. FORNECEDORES_PRODUTOS  (N:N  Fornecedor <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE fornecedores_produtos (
    fornecedor_id       INT            NOT NULL,
    produto_id          INT            NOT NULL,
    preco_custo         DECIMAL(10,2)  NOT NULL,
    prazo_entrega_dias  INT            NOT NULL DEFAULT 7,
    CONSTRAINT pk_fornecedores_produtos PRIMARY KEY (fornecedor_id, produto_id),
    CONSTRAINT fk_fp_fornecedor FOREIGN KEY (fornecedor_id) REFERENCES fornecedores (id) ON DELETE CASCADE,
    CONSTRAINT fk_fp_produto    FOREIGN KEY (produto_id)    REFERENCES produtos (id)    ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 15. AUDITORIA - registro de operações (diferencial)
-- ---------------------------------------------------------------------
CREATE TABLE auditoria (
    id           INT           NOT NULL AUTO_INCREMENT,
    usuario_id   INT           NULL,
    acao         VARCHAR(20)   NOT NULL COMMENT 'INSERIR, ALTERAR, EXCLUIR, LOGIN, VENDA...',
    tabela       VARCHAR(50)   NOT NULL,
    registro_id  INT           NULL,
    detalhes     VARCHAR(255)  NULL,
    data_hora    DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_auditoria PRIMARY KEY (id),
    CONSTRAINT fk_auditoria_usuario FOREIGN KEY (usuario_id) REFERENCES usuarios (id) ON DELETE SET NULL
) ENGINE=InnoDB;

-- =====================================================================
--  VIEW de apoio: produtos com estoque baixo
-- =====================================================================
CREATE VIEW vw_estoque_baixo AS
SELECT p.id, p.codigo, p.nome, c.nome AS categoria,
       e.quantidade, p.estoque_minimo
FROM produtos p
JOIN categorias c ON c.id = p.categoria_id
JOIN estoque e    ON e.produto_id = p.id
WHERE p.ativo = 1 AND e.quantidade <= p.estoque_minimo;

-- =====================================================================
--  MASSA DE TESTE
-- =====================================================================

-- Usuários (senhas: admin123 / venda123 / estoque123)
INSERT INTO usuarios (nome, login, senha_hash, perfil) VALUES
('Administrador',      'admin',    SHA2('admin123', 256),   'ADMIN'),
('Mariana Vendedora',  'mariana',  SHA2('venda123', 256),   'VENDEDOR'),
('Carlos Estoquista',  'carlos',   SHA2('estoque123', 256), 'ESTOQUISTA');

INSERT INTO categorias (nome, descricao) VALUES
('Material Escolar',  'Cadernos, lápis, borrachas, réguas'),
('Escritório',        'Grampeadores, clipes, pastas, envelopes'),
('Informática',       'Mouses, teclados, pendrives, cabos'),
('Livros',            'Livros didáticos e literatura'),
('Impressão',         'Impressoras, cartuchos e toners'),
('Papelaria Geral',   'Papéis, cartolinas, EVA, presentes');

INSERT INTO fornecedores (razao_social, cnpj, email, telefone, contato) VALUES
('Distribuidora Escolar Brasil LTDA', '11222333000181', 'vendas@escolarbrasil.com.br', '(11) 3333-1000', 'Renata'),
('Tech Suprimentos ME',               '22444666000171', 'contato@techsup.com.br',      '(11) 3333-2000', 'Fábio'),
('Editora Saber S.A.',                '33555777000171', 'pedidos@editorasaber.com.br', '(11) 3333-3000', 'Luciana'),
('Office Center Atacado LTDA',        '44666888000171', 'comercial@officecenter.com',  '(11) 3333-4000', 'Marcos');

INSERT INTO produtos (codigo, nome, descricao, categoria_id, preco_custo, preco_venda, estoque_minimo) VALUES
('7890001', 'Caderno 10 matérias 200 folhas', 'Capa dura',                1,  14.00,  29.90, 10),
('7890002', 'Caneta esferográfica azul',      'Ponta média 1.0mm',        1,   0.80,   2.50, 50),
('7890003', 'Lápis preto nº 2',               'Caixa unitária',           1,   0.50,   1.50, 50),
('7890004', 'Borracha branca',                'Borracha macia',           1,   0.40,   1.20, 30),
('7890005', 'Mochila escolar',                'Mochila com rodinhas',     1,  60.00, 129.90,  3),
('7890006', 'Grampeador 26/6',                'Metal, até 20 folhas',     2,  12.00,  24.90,  5),
('7890007', 'Caixa de clipes 2/0',            '100 unidades',             2,   2.00,   5.90, 10),
('7890008', 'Pasta catálogo 50 plásticos',    'Ofício',                   2,   8.00,  18.90,  5),
('7890009', 'Mouse óptico USB',               '1000 DPI',                 3,  15.00,  39.90,  5),
('7890010', 'Pendrive 32GB',                  'USB 3.0',                  3,  22.00,  49.90,  5),
('7890011', 'Teclado ABNT2 USB',              'Padrão brasileiro',        3,  35.00,  79.90,  3),
('7890012', 'Dom Casmurro',                   'Machado de Assis',         4,  12.00,  29.90,  3),
('7890013', 'Dicionário Português',           'Edição escolar',           4,  20.00,  44.90,  3),
('7890014', 'Impressora jato de tinta',       'Multifuncional Wi-Fi',     5, 350.00, 599.00,  2),
('7890015', 'Cartucho preto 664',             'Original',                 5,  35.00,  69.90,  5),
('7890016', 'Resma papel A4 500 folhas',      '75g/m²',                   6,  20.00,  34.90, 10),
('7890017', 'Cartolina branca',               '50x66cm',                  6,   0.70,   1.90, 20),
('7890018', 'Folha de EVA colorida',          '40x60cm',                  6,   1.00,   2.90, 20);

INSERT INTO estoque (produto_id, quantidade) VALUES
(1, 40), (2, 300), (3, 250), (4, 25), (5, 8), (6, 15), (7, 4), (8, 20),
(9, 12), (10, 3), (11, 6), (12, 10), (13, 2), (14, 4), (15, 18), (16, 60), (17, 100), (18, 8);

-- N:N Fornecedor <-> Produto
INSERT INTO fornecedores_produtos (fornecedor_id, produto_id, preco_custo, prazo_entrega_dias) VALUES
(1, 1, 14.00, 5), (1, 2, 0.80, 5), (1, 3, 0.50, 5), (1, 4, 0.40, 5), (1, 5, 60.00, 10),
(4, 6, 12.00, 7), (4, 7, 2.00, 7), (4, 8, 8.00, 7), (4, 16, 20.00, 3),
(2, 9, 15.00, 4), (2, 10, 22.00, 4), (2, 11, 35.00, 4), (2, 14, 350.00, 10), (2, 15, 35.00, 4),
(3, 12, 12.00, 15), (3, 13, 20.00, 15),
(1, 16, 21.00, 5), (1, 17, 0.70, 5), (1, 18, 1.00, 5);

INSERT INTO clientes (nome, cpf, email, telefone, endereco) VALUES
('Ana Paula Souza',     '52998224725', 'ana@email.com',     '(11) 98888-1111', 'Rua das Flores, 100 - São Paulo/SP'),
('Bruno Henrique Lima', '16899535009', 'bruno@email.com',   '(11) 98888-2222', 'Av. Paulista, 1500 - São Paulo/SP'),
('Camila Ferreira',     '39053344705', 'camila@email.com',  '(11) 98888-3333', 'Rua Vergueiro, 250 - São Paulo/SP'),
('Diego Martins',       '74697131401', 'diego@email.com',   '(11) 98888-4444', 'Rua Augusta, 800 - São Paulo/SP'),
('Escola Pequeno Saber','27548438923', 'compras@psaber.com','(11) 3222-5555',  'Rua do Ensino, 45 - Osasco/SP');

INSERT INTO promocoes (nome, desconto_percentual, data_inicio, data_fim, ativo) VALUES
('Volta às Aulas',     10.00, '2026-01-01', '2026-12-31', 1),
('Semana da Tecnologia',15.00, '2026-11-01', '2026-12-31', 1);

-- N:N Promoção <-> Produto
INSERT INTO promocoes_produtos (promocao_id, produto_id) VALUES
(1, 1), (1, 2), (1, 5), (2, 9), (2, 10), (2, 11);

-- Vendas de exemplo
INSERT INTO vendas (cliente_id, usuario_id, data_venda, subtotal, desconto, total, forma_pagamento) VALUES
(1,    2, NOW() - INTERVAL 6 DAY,  65.20,  2.99,  62.21, 'PIX'),
(2,    2, NOW() - INTERVAL 4 DAY,  89.80, 13.48,  76.32, 'CREDITO'),
(NULL, 2, NOW() - INTERVAL 2 DAY,  34.90,  0.00,  34.90, 'DINHEIRO'),
(5,    1, NOW() - INTERVAL 1 DAY, 164.80,  0.00, 164.80, 'DEBITO');

INSERT INTO itens_venda (venda_id, produto_id, quantidade, preco_unitario, desconto, subtotal) VALUES
(1,  1,  1, 29.90, 2.99, 26.91),
(1,  3,  2,  1.50, 0.00,  3.00),
(1, 12,  1, 29.90, 0.00, 29.90),
(1,  4,  2,  1.20, 0.00,  2.40),
(2,  9,  1, 39.90, 5.99, 33.91),
(2, 10,  1, 49.90, 7.49, 42.41),
(3, 16,  1, 34.90, 0.00, 34.90),
(4, 17, 50,  1.90, 0.00, 95.00),
(4, 18, 20,  2.90, 0.00, 58.00),
(4,  7,  2,  5.90, 0.00, 11.80);

-- Histórico de movimentações coerente com os saldos atuais
INSERT INTO movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, motivo, data_mov)
SELECT e.produto_id, 1, 'ENTRADA',
       e.quantidade + COALESCE((SELECT SUM(iv.quantidade) FROM itens_venda iv WHERE iv.produto_id = e.produto_id), 0),
       'Estoque inicial', NOW() - INTERVAL 7 DAY
FROM estoque e;

INSERT INTO movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, motivo, data_mov)
SELECT iv.produto_id, v.usuario_id, 'SAIDA', iv.quantidade, CONCAT('Venda #', v.id), v.data_venda
FROM itens_venda iv
JOIN vendas v ON v.id = iv.venda_id;

-- Pedidos de compra (N:N Pedido <-> Produto)
INSERT INTO pedidos_compra (fornecedor_id, usuario_id, data_pedido, status, total) VALUES
(2, 3, NOW() - INTERVAL 1 DAY, 'ABERTO', 790.00);

INSERT INTO itens_pedido_compra (pedido_id, produto_id, quantidade, custo_unitario) VALUES
(1, 10, 20, 22.00),
(1, 15, 10, 35.00);

INSERT INTO auditoria (usuario_id, acao, tabela, registro_id, detalhes) VALUES
(1, 'CARGA', 'sistema', NULL, 'Carga inicial da massa de teste');

-- =====================================================================
--  CONSULTAS DE CONFERÊNCIA (opcional)
-- =====================================================================
-- SELECT * FROM vw_estoque_baixo;
-- SELECT v.id, v.data_venda, c.nome, v.total FROM vendas v LEFT JOIN clientes c ON c.id = v.cliente_id;
