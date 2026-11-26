SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'nfes' AND COLUMN_NAME = 'informacoes_complementares');
SET @sql := IF(@existe = 0, 'ALTER TABLE nfes ADD COLUMN informacoes_complementares VARCHAR(500) NULL AFTER motivo_cancelamento', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
