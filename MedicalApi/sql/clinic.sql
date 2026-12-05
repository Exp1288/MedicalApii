
-- 1. Создание таблиц

CREATE TABLE patients (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    birth_date DATE NOT NULL,
    phone VARCHAR(20)
);

CREATE TABLE spravka_types (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    price NUMERIC(10, 2) NOT NULL CHECK (price > 0),
    valid_days INT NOT NULL
);

CREATE TABLE spravki (
    id SERIAL PRIMARY KEY,
    patient_id INT NOT NULL REFERENCES patients(id),
    spravka_type_id INT NOT NULL REFERENCES spravka_types(id),
    price NUMERIC(10, 2) NOT NULL,
    issued_at DATE NOT NULL DEFAULT CURRENT_DATE
);

-- 2. Добавление пациентов

INSERT INTO patients (name, birth_date, phone) VALUES
('Айбек Асанов', '1998-03-12', '0555123456'),
('Нургуль Токтосунова', '2003-07-25', '0700987654'),
('Бакыт Жумабаев', '1985-11-02', NULL),
('Айпери Садыкова', '2001-01-30', '0772345678'),
('Тимур Ким', '2006-09-14', '0509111222');

-- 3. Добавление типов справок

INSERT INTO spravka_types (name, price, valid_days) VALUES
('Справка 083', 100, 365),
('Санитарная книжка', 750, 365),
('Справка 086', 300, 180),
('Справка в бассейн', 200, 90);

-- 4. Добавление справок

INSERT INTO spravki (patient_id, spravka_type_id, price, issued_at) VALUES
(1, 1, 100, '2026-10-01'),
(1, 4, 200, '2026-10-15'),
(2, 2, 750, '2026-10-03'),
(2, 3, 300, '2026-11-02'),
(4, 3, 300, '2026-11-05'),
(5, 4, 200, '2026-11-06'),
(5, 1, 100, '2026-11-10');
-- 5. JOIN: Получить список справок с именами пациентов и названиями типов справок

SELECT
    patients.name AS patient_name,
    spravka_types.name AS spravka_name,
    spravki.price,
    spravki.issued_at
FROM spravki
JOIN patients
    ON spravki.patient_id = patients.id
JOIN spravka_types
    ON spravki.spravka_type_id = spravka_types.id;
-- 6. Статистика: количество выданных справок

SELECT COUNT(*) AS total_spravki
FROM spravki;


-- 7. Общая сумма выручки

SELECT SUM(price) AS total_revenue
FROM spravki;


-- 8. Количество справок у каждого пациента

SELECT
    patients.name,
    COUNT(spravki.id) AS spravki_count
FROM patients
LEFT JOIN spravki
    ON patients.id = spravki.patient_id
GROUP BY patients.id, patients.name;
-- 9. Проверка таблицы patients
SELECT * FROM patients;

-- 10. Проверка таблицы spravka_types
SELECT * FROM spravka_types;

-- 11. Проверка таблицы spravki
SELECT * FROM spravki;
-- 12. JOIN: Получение информации о выданных справках

SELECT
    patients.id AS patient_id,
    patients.name AS patient_name,
    spravka_types.name AS spravka_name,
    spravki.price,
    spravki.issued_at
FROM spravki
INNER JOIN patients
    ON spravki.patient_id = patients.id
INNER JOIN spravka_types
    ON spravki.spravka_type_id = spravka_types.id;
-- 13. Все пациенты по алфавиту
SELECT * FROM patients
ORDER BY name;


-- 14. Пациенты, родившиеся в 2000 году и позже
SELECT * FROM patients
WHERE birth_date >= '2000-01-01';


-- 15. Пациенты без телефона
SELECT * FROM patients
WHERE phone IS NULL;


-- 16. Поиск пациентов по части имени
SELECT * FROM patients
WHERE name ILIKE '%ай%';


-- 17. Все справки пациента с ID = 1
SELECT *
FROM spravki s
JOIN spravka_types t ON s.spravka_type_id = t.id
WHERE s.patient_id = 1;


-- 18. Справки за ноябрь 2026 года
SELECT * FROM spravki
WHERE issued_at >= '2026-11-01'
AND issued_at < '2026-12-01';


-- 19. Самая дорогая справка
SELECT * FROM spravka_types
ORDER BY price DESC
LIMIT 1;


-- 20. Количество и сумма справок за ноябрь
SELECT
    COUNT(*) AS count,
    SUM(price) AS total
FROM spravki
WHERE issued_at >= '2026-11-01'
AND issued_at < '2026-12-01';


-- 21. Изменение цены справки
UPDATE spravka_types
SET price = 150
WHERE id = 1;


-- 22. Удаление справки с ID = 7
DELETE FROM spravki
WHERE id = 7;


-- 23. Количество справок у каждого пациента
SELECT
    patient_id,
    COUNT(*) AS total
FROM spravki
GROUP BY patient_id;