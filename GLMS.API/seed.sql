/* 1. Clear all tables */

DELETE FROM ServiceRequests;
DELETE FROM Contracts;
DELETE FROM Users;
DELETE FROM Clients;

IF (SELECT last_value FROM sys.identity_columns WHERE OBJECT_NAME(object_id) = 'ServiceRequests') IS NOT NULL
    DBCC CHECKIDENT ('ServiceRequests', RESEED, 0);
IF (SELECT last_value FROM sys.identity_columns WHERE OBJECT_NAME(object_id) = 'Contracts') IS NOT NULL
    DBCC CHECKIDENT ('Contracts',       RESEED, 0);
IF (SELECT last_value FROM sys.identity_columns WHERE OBJECT_NAME(object_id) = 'Users') IS NOT NULL
    DBCC CHECKIDENT ('Users',           RESEED, 0);
IF (SELECT last_value FROM sys.identity_columns WHERE OBJECT_NAME(object_id) = 'Clients') IS NOT NULL
    DBCC CHECKIDENT ('Clients',         RESEED, 0);

/* 2. Clients */

INSERT INTO Clients (Name, Email, PhoneNumber, Address, Region)
VALUES
    ('Ferrari',      'hi@ferrari.com',      '+39 02 2431',       'Via Abetone Inferiore 4, Maranello, Italy',       'Europe'),
    ('Porsche',      'hi@porsche.com',       '+49 711 91100',     'Porscheplatz 1, Stuttgart, Germany',              'Europe'),
    ('Lamborghini',  'hi@lamborghini.com',   '+39 051 6817611',   'Via Modena 12, Sant Agata Bolognese, Italy',      'Europe');

/* 3. Users */

INSERT INTO Users (Name, Username, Email, FirebaseUuid, Role, ClientId)
VALUES
    ('TechMove Admin',    'admin_techmove',    'admin@techmove.com',    'lPRqNvmNofNoKweGZw6bXQHszXy1', 'Admin',   NULL),
    ('TechMove Manager',  'manager_techmove',  'manager@techmove.com',  'md6UPNodRphjPJNZ0HzXPV9EyuB3', 'Manager', NULL),
    ('TechMove Sales',    'sales_techmove',    'sales@techmove.com',    '10L7Wc8g9SN8QKMvUFs4SxyqrkQ2', 'Sales',   NULL),
    ('Ferrari',           'ferrari',           'hi@ferrari.com',        'uAksTJ6PTde7L1gRY6pJ2IURJ6b2', 'Client',  1),
    ('Porsche',           'porsche',           'hi@porsche.com',        'ioiYxQprcAaHGQcg8PhuFPaPZeU2', 'Client',  2),
    ('Lamborghini',       'lamborghini',       'hi@lamborghini.com',    'RbUksRFcXaO1cfk4fLIFZ5grpEf2', 'Client',  3);

/* 4. Contracts */

INSERT INTO Contracts (Name, ClientId, StartDate, EndDate, ServiceLevel, Status, StoredFileName, OriginalFileName)
VALUES
    ('Ferrari Premium Support',           1, '2025-01-01', '2026-12-31', 2, 1, 'a3e356f4-38c5-4725-965e-50fdf2c3d30f.pdf', 'Ferrari Contract.pdf'),
    ('Ferrari Legacy Migration',          1, '2023-06-01', '2024-06-01', 0, 2, NULL, NULL),
    ('Ferrari Infrastructure Overhaul',   1, '2025-03-01', '2026-03-01', 1, 3, NULL, NULL),
    ('Porsche Express Maintenance',       2, '2025-06-01', '2026-06-01', 1, 1, 'd1495629-15ca-4174-929d-0415babfcc9a.pdf', 'Porsche Contract.pdf'),
    ('Porsche Standard IT Support',       2, '2025-01-15', '2026-01-15', 0, 1, '752067ac-9aa4-4d14-b86c-5a5563fd4ee1.pdf', 'Porsche Contract.pdf'),
    ('Porsche Network Expansion',         2, '2026-08-01', '2027-08-01', 2, 0, NULL, NULL),
    ('Lamborghini Premium IT Services',   3, '2025-03-01', '2027-02-28', 2, 1, '85f9d2f0-7489-4152-966e-f2b9d9d27f31.pdf', 'Lamborghini SR.pdf'),
    ('Lamborghini Operations Support',    3, '2025-07-01', '2026-07-01', 0, 1, 'd4512cb7-4b31-48e1-bef3-688fe1e2a9c8.pdf', 'Lamborghini SR.pdf'),
    ('Lamborghini Legacy Audit',          3, '2022-01-01', '2023-12-31', 1, 2, NULL, NULL),
    ('Lamborghini Cloud Migration',       3, '2026-09-01', '2027-09-01', 0, 0, NULL, NULL);

/* 5. Service Requests */

INSERT INTO ServiceRequests (ContractId, Description, CostOriginal, OriginalCurrency, CostZar, ExchangeRate, Status, CreatedAt, StoredFileName, OriginalFileName)
VALUES
    (1, 'Replace server infrastructure - 3 new rack units',         45000.00, 'USD', 832500.00,  18.500000, 0, '2025-03-10 08:00:00', NULL, NULL),
    (1, 'Network security audit and penetration testing',           12000.00, 'EUR', 242400.00,  20.200000, 1, '2025-04-05 09:30:00', NULL, NULL),
    (1, 'Staff IT training programme - 20 users',                    8500.00, 'USD', 157250.00,  18.500000, 2, '2025-02-14 11:00:00', NULL, NULL),
    (1, 'Annual Microsoft 365 licence renewal',                      6200.00, 'USD', 114700.00,  18.500000, 3, '2025-01-20 10:00:00', NULL, NULL),
    (4, 'Implement cloud backup solution',                          22000.00, 'USD', 407000.00,  18.500000, 0, '2025-07-01 10:00:00', NULL, NULL),
    (4, 'VPN setup and remote access configuration',                 9500.00, 'GBP', 219450.00,  23.100000, 1, '2025-08-15 14:00:00', '78d4c509-94bc-46ba-af5d-fec5411f49e7.pdf', 'Porsche SR.pdf'),
    (4, 'Endpoint detection and response rollout - 50 devices',    17800.00, 'USD', 329300.00,  18.500000, 2, '2025-07-20 09:00:00', NULL, NULL),
    (5, 'Helpdesk system migration to Freshservice',               11500.00, 'USD', 212750.00,  18.500000, 0, '2025-03-01 08:30:00', NULL, NULL),
    (5, 'Active Directory restructure and cleanup',                  7200.00, 'GBP', 166320.00,  23.100000, 1, '2025-04-10 13:00:00', NULL, NULL),
    (5, 'Monthly patch management cycle - Q2',                       3500.00, 'USD',  64750.00,  18.500000, 2, '2025-06-30 17:00:00', NULL, NULL),
    (7, 'CRM system integration and full data migration',           31500.00, 'USD', 582750.00,  18.500000, 0, '2025-05-20 09:00:00', NULL, NULL),
    (7, 'Cybersecurity monitoring subscription - annual',           15000.00, 'USD', 277500.00,  18.500000, 1, '2025-06-01 10:30:00', NULL, NULL),
    (7, 'Hardware refresh - 15 workstations',                       18000.00, 'EUR', 363600.00,  20.200000, 0, '2026-01-10 08:45:00', '01733fdb-a7a9-45ca-b000-c893d317c37e.pdf', 'Lamborghini SR.pdf'),
    (7, 'Disaster recovery plan implementation',                    28000.00, 'USD', 518000.00,  18.500000, 1, '2025-09-05 11:00:00', NULL, NULL),
    (8, 'Office 365 tenant migration - 80 mailboxes',               14000.00, 'EUR', 282800.00,  20.200000, 2, '2025-07-15 10:00:00', NULL, NULL),
    (8, 'Wi-Fi infrastructure upgrade - 3 floors',                   9800.00, 'GBP', 226380.00,  23.100000, 1, '2025-08-01 09:00:00', NULL, NULL),
    (8, 'Quarterly IT health check and reporting',                   4500.00, 'USD',  83250.00,  18.500000, 2, '2025-10-31 16:00:00', NULL, NULL),
    (8, 'Deliver V12 SVJ Engines',                                  88000.00, 'AED', 396404.80,   4.504600, 0, '2026-06-08 07:36:35', '32a27063-f886-49f5-9560-9b901ba3962e.pdf', 'Lamborghini SR.pdf');
