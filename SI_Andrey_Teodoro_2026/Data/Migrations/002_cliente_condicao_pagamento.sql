SET @existe := (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'clientes' AND COLUMN_NAME = 'condicao_pagamento_id');
SET @sql := IF(@existe = 0, 'ALTER TABLE clientes ADD COLUMN condicao_pagamento_id INT NULL AFTER limite_credito', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @existe := (SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'clientes' AND CONSTRAINT_NAME = 'fk_clientes_condicao' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
SET @sql := IF(@existe = 0, 'ALTER TABLE clientes ADD CONSTRAINT fk_clientes_condicao FOREIGN KEY (condicao_pagamento_id) REFERENCES condicoes_pagamentos(id) ON DELETE SET NULL', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
