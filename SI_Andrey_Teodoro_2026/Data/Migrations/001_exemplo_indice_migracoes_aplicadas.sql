SET @existe := (SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'migracoes_aplicadas' AND INDEX_NAME = 'idx_migracoes_aplicado_em');
SET @sql := IF(@existe = 0, 'CREATE INDEX idx_migracoes_aplicado_em ON migracoes_aplicadas (aplicado_em)', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
