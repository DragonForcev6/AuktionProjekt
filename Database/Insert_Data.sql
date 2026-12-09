USE auktioner;

INSERT INTO `Köksredskap`
    (Namn, Pris, Beskrivning)
VALUES
    ('Tefal Stekpanna 28 cm', 599.00, 'Non-stick stekpanna'),
    ('IKEA 365+ Kastrull 5 liter', 349.00, 'Rostfri kastrull med lock'),
    ('Global G-2 Kockkniv', 1099.00, 'Professionell kockkniv med 20 cm blad'),
    ('Victorinox Brödkniv 21 cm', 399.00, 'Tandad brödkniv'),
    ('Bosch MFQ4030 Elvisp', 699.00, 'Elektrisk elvisp'),
    ('Philips Blender', 799.00, 'Mixer för smoothies'),
    ('Nordic Ware Bakform', 299.00, 'Bakform för kakor och tårtor'),
    ('KitchenAid Degskrapa', 149.00, 'Silikonskrapa för bakning')
ON DUPLICATE KEY UPDATE
    Namn = VALUES(Namn);