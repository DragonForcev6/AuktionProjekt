-- Roll back the live Docker FK target change from 2026-12-17.
-- This points seller/buyer back to the legacy mojibake table name.
-- Run from the project directory with:
-- Get-Content -Raw .\docker-rollback-fk-fix.sql | docker compose exec -T database sh -c 'mysql -uroot -p"$MYSQL_ROOT_PASSWORD" auktioner'

SET @legacy_user_table = CONVERT(0x416E76C383C2A46E64617265 USING utf8mb4);

ALTER TABLE `Auktioner` DROP FOREIGN KEY `fk_auktioner_seller`;
SET @ddl = CONCAT(
    'ALTER TABLE `Auktioner` ADD CONSTRAINT `fk_auktioner_seller` ',
    'FOREIGN KEY (`seller_id`) REFERENCES `', @legacy_user_table, '` (`id`)'
);
PREPARE rollback_auction_fk FROM @ddl;
EXECUTE rollback_auction_fk;
DEALLOCATE PREPARE rollback_auction_fk;

ALTER TABLE `Bud` DROP FOREIGN KEY `fk_bud_buyer`;
SET @ddl = CONCAT(
    'ALTER TABLE `Bud` ADD CONSTRAINT `fk_bud_buyer` ',
    'FOREIGN KEY (`buyer_id`) REFERENCES `', @legacy_user_table, '` (`id`)'
);
PREPARE rollback_bid_fk FROM @ddl;
EXECUTE rollback_bid_fk;
DEALLOCATE PREPARE rollback_bid_fk;
