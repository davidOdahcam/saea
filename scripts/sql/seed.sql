/* - Idempotente: pode ser executada mais de uma vez sem duplicar dados.
   - Exige o esquema criado pelas migrations (a API as aplica ao iniciar).
   - Senhas dos usuários de teste (hash PBKDF2 no formato v1.100000.salt.hash):
       admin@saea.ufrrj.br   -> Admin@123
       gestor@saea.ufrrj.br  -> Gestor@123
       aluno@saea.ufrrj.br   -> Aluno@123
     Use estes usuários apenas em desenvolvimento. */

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM Buildings WHERE Code = 'BCP')
    INSERT INTO Buildings (Id, Code, Name, MinAdvanceMinutes, MaxAdvanceDays, SlotMinutes, CreatedAt, UpdatedAt)
    VALUES (NEWID(), 'BCP', N'Biblioteca Central', 5, 30, 30, SYSUTCDATETIME(), NULL);

/* Horário de Brasília. Sábado e domingo não têm registro: a biblioteca
   não abre. Nos bancos carregados antes com outro horário (até novembro
   de 2026: 20h e sábado até 17h), os dias são corrigidos e o sábado é
   retirado. DayOfWeek: Sunday = 0, Monday = 1, ..., Saturday = 6. */
DECLARE @hours TABLE (DayOfWeek int PRIMARY KEY, OpensAt time NOT NULL, ClosesAt time NOT NULL);
INSERT INTO @hours (DayOfWeek, OpensAt, ClosesAt) VALUES
    (1, '08:00', '22:00'),
    (2, '08:00', '22:00'),
    (3, '08:00', '22:00'),
    (4, '08:00', '22:00'),
    (5, '08:00', '22:00');

DELETE o
FROM OperatingHours o
JOIN Buildings b ON b.Id = o.BuildingId
WHERE b.Code = 'BCP'
  AND NOT EXISTS (SELECT 1 FROM @hours h WHERE h.DayOfWeek = o.DayOfWeek);

UPDATE o
SET OpensAt = h.OpensAt, ClosesAt = h.ClosesAt, IsClosed = 0, UpdatedAt = SYSUTCDATETIME()
FROM OperatingHours o
JOIN Buildings b ON b.Id = o.BuildingId
JOIN @hours h ON h.DayOfWeek = o.DayOfWeek
WHERE b.Code = 'BCP'
  AND (o.OpensAt <> h.OpensAt OR o.ClosesAt <> h.ClosesAt OR o.IsClosed = 1);

INSERT INTO OperatingHours (Id, BuildingId, DayOfWeek, OpensAt, ClosesAt, IsClosed, CreatedAt, UpdatedAt)
SELECT NEWID(), b.Id, h.DayOfWeek, h.OpensAt, h.ClosesAt, 0, SYSUTCDATETIME(), NULL
FROM Buildings b
CROSS JOIN @hours h
WHERE b.Code = 'BCP'
  AND NOT EXISTS (SELECT 1 FROM OperatingHours o WHERE o.BuildingId = b.Id AND o.DayOfWeek = h.DayOfWeek);

INSERT INTO Floors (Id, BuildingId, Code, Name, Level, SvgKey, CreatedAt, UpdatedAt)
SELECT NEWID(), b.Id, v.Code, v.Name, v.Level, v.SvgKey, SYSUTCDATETIME(), NULL
FROM Buildings b
CROSS JOIN (VALUES
    ('BCP01', N'Pavimento 1', 1, 'bcp01'),
    ('BCP02', N'Pavimento 2', 2, 'bcp02')
) AS v(Code, Name, Level, SvgKey)
WHERE b.Code = 'BCP'
  AND NOT EXISTS (SELECT 1 FROM Floors f WHERE f.BuildingId = b.Id AND f.Code = v.Code);

/* UserRole: Member = 1, Manager = 2, Admin = 3; só o gestor tem edifício.
   Até novembro de 2026 os usuários usavam o domínio saea.local: o UPDATE
   renomeia as contas dos bancos já carregados, sem duplicá-las. */
UPDATE u
SET Email = v.NewEmail, UpdatedAt = SYSUTCDATETIME()
FROM Users u
JOIN (VALUES
    ('admin@saea.local',  'admin@saea.ufrrj.br'),
    ('gestor@saea.local', 'gestor@saea.ufrrj.br'),
    ('aluno@saea.local',  'aluno@saea.ufrrj.br')
) AS v(OldEmail, NewEmail) ON u.Email = v.OldEmail
WHERE NOT EXISTS (SELECT 1 FROM Users x WHERE x.Email = v.NewEmail);

INSERT INTO Users (Id, Email, FullName, PasswordHash, Role, BuildingId, IsActive, CreatedAt, UpdatedAt)
SELECT NEWID(), v.Email, v.FullName, v.PasswordHash, v.Role,
       CASE WHEN v.Role = 2 THEN (SELECT b.Id FROM Buildings b WHERE b.Code = 'BCP') END,
       1, SYSUTCDATETIME(), NULL
FROM (VALUES
    ('admin@saea.ufrrj.br',  N'Administrador',         'v1.100000.hctXZilMkaB+7IGobIdoCg==.j6JnXN27G8Pj8rvDjfqubo/KSsj7lVRjhPwSCUuULnw=', 3),
    ('gestor@saea.ufrrj.br', N'Gestora da Biblioteca', 'v1.100000.evDuUusFUCMLRkfpDOsKnA==.4EqPLCSTSVjK2H+C3YR9uIWv3CbElpNuFiZSbgHYTsw=', 2),
    ('aluno@saea.ufrrj.br',  N'Aluno de Teste',        'v1.100000.ngy5O2wSk78pUm+glbIaiw==.X6DV3LCWJO3jJND+EVs0hQ5dbQQkhMm4+Ye8lPBLpH8=', 1)
) AS v(Email, FullName, PasswordHash, Role)
WHERE NOT EXISTS (SELECT 1 FROM Users u WHERE u.Email = v.Email);

COMMIT TRANSACTION;

PRINT 'Carga inicial aplicada.';
