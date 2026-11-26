SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'tipo_operacao');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN tipo_operacao ENUM(''SAIDA'',''ENTRADA'') NOT NULL DEFAULT ''SAIDA'' AFTER transportadora_id', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'tipo_operacao' AND COLUMN_TYPE = 'enum(''SAIDA'',''ENTRADA'')');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes MODIFY COLUMN tipo_operacao ENUM(''SAIDA'',''ENTRADA'') NOT NULL DEFAULT ''SAIDA''', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'finalidade');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN finalidade ENUM(''NORMAL'',''DEVOLUCAO'') NOT NULL DEFAULT ''NORMAL'' AFTER tipo_operacao', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'nfe_referenciada_id');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN nfe_referenciada_id INT NULL AFTER finalidade', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'chave_referenciada');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN chave_referenciada CHAR(44) NULL AFTER nfe_referenciada_id', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'cfop');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN cfop CHAR(4) NULL AFTER chave_referenciada', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'natureza_operacao');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN natureza_operacao VARCHAR(60) NULL AFTER cfop', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'motivo_cancelamento');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN motivo_cancelamento VARCHAR(255) NULL AFTER status_nfe', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'fornecedor_id');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN fornecedor_id INT NULL AFTER cliente_id', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'compra_id');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN compra_id INT NULL AFTER venda_id', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'cliente_id' AND IS_NULLABLE = 'YES');
SET @fk_checks := @@FOREIGN_KEY_CHECKS;
SET FOREIGN_KEY_CHECKS = 0;
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes MODIFY COLUMN cliente_id INT NULL', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
SET FOREIGN_KEY_CHECKS = @fk_checks;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND CONSTRAINT_NAME = 'fk_nfes_referenciada' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD CONSTRAINT fk_nfes_referenciada FOREIGN KEY (nfe_referenciada_id) REFERENCES nfes(id) ON DELETE NO ACTION', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND CONSTRAINT_NAME = 'fk_nfes_fornecedor' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD CONSTRAINT fk_nfes_fornecedor FOREIGN KEY (fornecedor_id) REFERENCES fornecedores(id) ON DELETE NO ACTION', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND CONSTRAINT_NAME = 'fk_nfes_compra' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD CONSTRAINT fk_nfes_compra FOREIGN KEY (compra_id) REFERENCES compras(id) ON DELETE SET NULL', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND INDEX_NAME = 'idx_nfes_venda');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD INDEX idx_nfes_venda (venda_id)', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @indice := (SELECT s.INDEX_NAME FROM information_schema.STATISTICS s WHERE s.TABLE_SCHEMA = DATABASE() AND s.TABLE_NAME = 'nfes' AND s.COLUMN_NAME = 'venda_id' AND s.NON_UNIQUE = 0 AND s.INDEX_NAME <> 'PRIMARY' AND (SELECT COUNT(*) FROM information_schema.STATISTICS s2 WHERE s2.TABLE_SCHEMA = s.TABLE_SCHEMA AND s2.TABLE_NAME = s.TABLE_NAME AND s2.INDEX_NAME = s.INDEX_NAME) = 1 LIMIT 1);
SET @sql := IF(@indice IS NULL, 'DO 0', CONCAT('ALTER TABLE nfes DROP INDEX `', @indice, '`'));
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes_produtos' AND COLUMN_NAME = 'venda_item_id');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes_produtos ADD COLUMN venda_item_id INT NULL AFTER produto_variacao_id', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes_produtos' AND COLUMN_NAME = 'compra_item_id');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes_produtos ADD COLUMN compra_item_id INT NULL AFTER venda_item_id', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes_produtos' AND CONSTRAINT_NAME = 'fk_nfes_prod_venda_item' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes_produtos ADD CONSTRAINT fk_nfes_prod_venda_item FOREIGN KEY (venda_item_id) REFERENCES vendas_itens(id) ON DELETE NO ACTION', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes_produtos' AND CONSTRAINT_NAME = 'fk_nfes_prod_compra_item' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes_produtos ADD CONSTRAINT fk_nfes_prod_compra_item FOREIGN KEY (compra_item_id) REFERENCES compras_itens(id) ON DELETE NO ACTION', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

UPDATE vendas v LEFT JOIN nfes n ON n.id = v.nfe_id SET v.nfe_id = NULL WHERE v.nfe_id IS NOT NULL AND n.id IS NULL;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'vendas' AND CONSTRAINT_NAME = 'fk_vendas_nfe' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE vendas ADD CONSTRAINT fk_vendas_nfe FOREIGN KEY (nfe_id) REFERENCES nfes(id) ON DELETE SET NULL', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
