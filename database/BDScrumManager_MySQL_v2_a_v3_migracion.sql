-- =========================================================
-- SCRUM Manager - Migración v2 -> v3
-- Motor: MySQL 9.4 / MariaDB 10.5 · Curso TI-162 · CUC 3-2026
--
-- Aplicar UNA SOLA VEZ sobre una base ya creada con
-- BDScrumManager_MySQL.sql (v2) y, si aplica, con datos ya cargados.
-- Ejecutar de arriba a abajo, en orden; cada paso depende del anterior.
--
-- Usa information_schema para encontrar los nombres de los CHECK
-- que el motor generó automáticamente en v2 (Roles.Nombre y
-- HistoriasUsuario.Estimacion se declararon sin nombre explícito),
-- porque ese nombre puede no ser igual entre el local y Plesk.
-- =========================================================

set names utf8mb4;

-- =========================================================
-- 1) Roles: "Miembro del Equipo" pasa a llamarse "Desarrollador"
-- =========================================================

set @ck_roles := (
  select tc.CONSTRAINT_NAME
  from information_schema.TABLE_CONSTRAINTS tc
  where tc.CONSTRAINT_SCHEMA = database()
    and tc.TABLE_NAME = 'Roles'
    and tc.CONSTRAINT_TYPE = 'CHECK'
  limit 1
);
set @sql := concat('alter table Roles drop check `', @ck_roles, '`');
prepare stmt from @sql;
execute stmt;
deallocate prepare stmt;

update Roles set Nombre = 'Desarrollador' where Nombre = 'Miembro del Equipo';

alter table Roles
  add constraint ck_Roles_Nombre
  check (Nombre in ('Administrador', 'Product Owner', 'Scrum Master', 'Desarrollador'));

-- =========================================================
-- 2) Proyectos: duración por defecto del Sprint (para proyectar entregas)
-- =========================================================

alter table Proyectos
  add column DuracionSprintDias int not null default 14 check (DuracionSprintDias > 0) after FechaCierre;

-- =========================================================
-- 3) Usuarios: proyecto activo recordado entre sesiones
-- =========================================================

alter table Usuarios
  add column IdUltimoProyecto int null after IdRol,
  add constraint fk_Usuarios_IdUltimoProyecto
    foreign key (IdUltimoProyecto) references Proyectos (IdProyecto) on delete set null;

-- =========================================================
-- 4) ProyectoMiembros: capacidad habitual del desarrollador por Sprint
-- =========================================================

alter table ProyectoMiembros
  add column CapacidadPuntosSprint int not null default 0 check (CapacidadPuntosSprint >= 0);

-- =========================================================
-- 5) HistoriasUsuario: la estimación ya no puede quedar en null, inicia en 0
-- =========================================================

set @ck_estimacion := (
  select cc.CONSTRAINT_NAME
  from information_schema.CHECK_CONSTRAINTS cc
  join information_schema.TABLE_CONSTRAINTS tc
    on tc.CONSTRAINT_SCHEMA = cc.CONSTRAINT_SCHEMA and tc.CONSTRAINT_NAME = cc.CONSTRAINT_NAME
  where cc.CONSTRAINT_SCHEMA = database()
    and tc.TABLE_NAME = 'HistoriasUsuario'
    and cc.CHECK_CLAUSE like '%Estimacion%'
  limit 1
);
set @sql := concat('alter table HistoriasUsuario drop check `', @ck_estimacion, '`');
prepare stmt from @sql;
execute stmt;
deallocate prepare stmt;

update HistoriasUsuario set Estimacion = 0 where Estimacion is null;

alter table HistoriasUsuario
  modify column Estimacion int not null default 0,
  add constraint ck_HistoriasUsuario_Estimacion check (Estimacion >= 0);

-- =========================================================
-- 6) CriteriosAceptacion: estado propio del criterio
-- =========================================================

alter table CriteriosAceptacion
  add column Estado varchar(10) not null default 'Pendiente' check (Estado in ('Pendiente', 'Aprobado', 'Rechazado'));

-- =========================================================
-- 7) Reuniones y participantes (tablas nuevas)
-- =========================================================

create table Reuniones
(
IdReunion int auto_increment primary key,
IdProyecto int not null,
IdSprint int null,
Tipo varchar(20) not null check (Tipo in ('Refinamiento', 'Planificación', 'Revisión', 'Retrospectiva', 'Diaria')),
Fecha date not null,
HoraInicio time not null,
HoraFin time not null,
Estado varchar(15) not null check (Estado in ('Programada', 'Realizada', 'Cancelada')),
Notas varchar(500) null,
constraint ck_Reuniones_Horas check (HoraInicio < HoraFin),
constraint fk_Reuniones_IdProyecto foreign key (IdProyecto) references Proyectos (IdProyecto),
constraint fk_Reuniones_IdSprint foreign key (IdSprint) references Sprints (IdSprint)
) engine = InnoDB default charset = utf8mb4;

create table ReunionParticipantes
(
IdReunionParticipante int auto_increment primary key,
IdReunion int not null,
IdUsuario int not null,
Asistio boolean not null default false,
constraint uq_ReunionParticipantes_Reunion_Usuario unique (IdReunion, IdUsuario),
constraint fk_ReunionParticipantes_IdReunion foreign key (IdReunion) references Reuniones (IdReunion),
constraint fk_ReunionParticipantes_IdUsuario foreign key (IdUsuario) references Usuarios (IdUsuario)
) engine = InnoDB default charset = utf8mb4;

-- =========================================================
-- 8) Aprobaciones: vínculo opcional con la reunión donde se aprobó/rechazó
-- =========================================================

alter table Aprobaciones
  add column IdReunion int null after IdAprobador,
  add constraint fk_Aprobaciones_IdReunion foreign key (IdReunion) references Reuniones (IdReunion);

-- =========================================================
-- 9) Trigger: al aprobar/rechazar un criterio, se actualiza su Estado
-- =========================================================

DELIMITER //

create trigger tr_Aprobaciones_ActualizarCriterio
after insert on Aprobaciones
for each row
begin
if new.IdCriterio is not null then
update CriteriosAceptacion set Estado = new.Resultado where IdCriterio = new.IdCriterio;
end if;
end//

DELIMITER ;

-- =========================================================
-- 10) Planning Poker (tablas nuevas)
-- =========================================================

-- Fase 5b: IdReunion (vínculo opcional a una reunión de Refinamiento o Planificación),
-- RondaActual y Revelada (mientras está en false solo se sabe quién votó, no el valor).
create table SesionesPlanningPoker
(
IdSesionPoker int auto_increment primary key,
IdHistoria int not null,
IdModerador int not null,
IdReunion int null,
Estado varchar(15) not null check (Estado in ('Abierta', 'Cerrada', 'Cancelada')),
RondaActual int not null default 1 check (RondaActual > 0),
Revelada boolean not null default false,
EstimacionFinal int null check (EstimacionFinal >= 0),
FechaInicio datetime not null default current_timestamp,
FechaCierre datetime null,
constraint fk_SesionesPlanningPoker_IdHistoria foreign key (IdHistoria) references HistoriasUsuario (IdHistoria),
constraint fk_SesionesPlanningPoker_IdModerador foreign key (IdModerador) references Usuarios (IdUsuario),
constraint fk_SesionesPlanningPoker_IdReunion foreign key (IdReunion) references Reuniones (IdReunion)
) engine = InnoDB default charset = utf8mb4;

create table VotosPlanningPoker
(
IdVoto int auto_increment primary key,
IdSesionPoker int not null,
IdUsuario int not null,
Ronda int not null check (Ronda > 0),
Valor int not null check (Valor >= 0),
Fecha datetime not null default current_timestamp,
constraint uq_VotosPlanningPoker_Sesion_Usuario_Ronda unique (IdSesionPoker, IdUsuario, Ronda),
constraint fk_VotosPlanningPoker_IdSesionPoker foreign key (IdSesionPoker) references SesionesPlanningPoker (IdSesionPoker),
constraint fk_VotosPlanningPoker_IdUsuario foreign key (IdUsuario) references Usuarios (IdUsuario)
) engine = InnoDB default charset = utf8mb4;

-- =========================================================
-- 11) Microtareas (tabla nueva)
-- =========================================================

create table Microtareas
(
IdMicrotarea int auto_increment primary key,
IdTarea int not null,
IdUsuario int not null,
Descripcion varchar(300) not null,
Fecha date not null,
Horas decimal(4,1) not null check (Horas > 0),
Completada boolean not null default false,
constraint fk_Microtareas_IdTarea foreign key (IdTarea) references Tareas (IdTarea),
constraint fk_Microtareas_IdUsuario foreign key (IdUsuario) references Usuarios (IdUsuario)
) engine = InnoDB default charset = utf8mb4;

-- =========================================================
-- 12) ParametrosAlerta y Notificaciones (tablas nuevas, sin envío de correo)
-- =========================================================

create table ParametrosAlerta
(
IdParametroAlerta int auto_increment primary key,
IdProyecto int null,
DiasAnticipacionVencimiento int not null default 2 check (DiasAnticipacionVencimiento >= 0),
DiasImpedimentoSinResolver int not null default 3 check (DiasImpedimentoSinResolver >= 0),
constraint uq_ParametrosAlerta_IdProyecto unique (IdProyecto),
constraint fk_ParametrosAlerta_IdProyecto foreign key (IdProyecto) references Proyectos (IdProyecto)
) engine = InnoDB default charset = utf8mb4;

insert into ParametrosAlerta (IdProyecto, DiasAnticipacionVencimiento, DiasImpedimentoSinResolver)
values (null, 2, 3);

create table Notificaciones
(
IdNotificacion int auto_increment primary key,
IdUsuario int not null,
Tipo varchar(20) not null check (Tipo in ('Vencimiento', 'TareaFinalizada', 'HistoriaCumplida', 'Impedimento')),
Titulo varchar(150) not null,
Mensaje varchar(500) not null,
Enlace varchar(300) null,
Leida boolean not null default false,
Fecha datetime not null default current_timestamp,
constraint fk_Notificaciones_IdUsuario foreign key (IdUsuario) references Usuarios (IdUsuario)
) engine = InnoDB default charset = utf8mb4;

-- =========================================================
-- 13) Impedimentos: marcar si se debe llevar a la reunión del Sprint (Fase 4a)
-- =========================================================

alter table Impedimentos
  add column LlevarAReunion boolean not null default false after FechaResolucion;

-- =========================================================
-- 14) Impedimentos: flujo de estados completo y comentarios con evidencia (Entrega final)
-- =========================================================

alter table SeguimientoImpedimentos
  add column Evidencia varchar(300) null after Comentario;

-- Se agrega 'Cancelado' al check de Impedimentos.Estado. Se busca el nombre del check existente
-- por su contenido (no por nombre) porque se creó sin nombre explícito en la tabla original.
SET @nombre_check := (
    SELECT cc.CONSTRAINT_NAME
    FROM information_schema.CHECK_CONSTRAINTS cc
    JOIN information_schema.TABLE_CONSTRAINTS tc
      ON tc.CONSTRAINT_SCHEMA = cc.CONSTRAINT_SCHEMA AND tc.CONSTRAINT_NAME = cc.CONSTRAINT_NAME
    WHERE cc.CONSTRAINT_SCHEMA = DATABASE()
      AND tc.TABLE_NAME = 'Impedimentos'
      AND cc.CHECK_CLAUSE LIKE '%Resuelto%' AND cc.CHECK_CLAUSE LIKE '%Abierto%'
    LIMIT 1
);
SET @sql_drop := CONCAT('ALTER TABLE Impedimentos DROP CHECK ', @nombre_check, ';');
PREPARE stmt FROM @sql_drop;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

alter table Impedimentos
  add constraint ck_Impedimentos_Estado check (Estado in ('Abierto', 'En atención', 'Resuelto', 'Cancelado'));

-- Se relaja ck_Impedimentos_ConResponsable: un impedimento Cancelado no necesita responsable asignado.
SET @nombre_check := (
    SELECT cc.CONSTRAINT_NAME
    FROM information_schema.CHECK_CONSTRAINTS cc
    JOIN information_schema.TABLE_CONSTRAINTS tc
      ON tc.CONSTRAINT_SCHEMA = cc.CONSTRAINT_SCHEMA AND tc.CONSTRAINT_NAME = cc.CONSTRAINT_NAME
    WHERE cc.CONSTRAINT_SCHEMA = DATABASE()
      AND tc.TABLE_NAME = 'Impedimentos'
      AND cc.CHECK_CLAUSE LIKE '%IdResponsable%'
    LIMIT 1
);
SET @sql_drop := CONCAT('ALTER TABLE Impedimentos DROP CHECK ', @nombre_check, ';');
PREPARE stmt FROM @sql_drop;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

alter table Impedimentos
  add constraint ck_Impedimentos_ConResponsable check (Estado in ('Abierto', 'Cancelado') or IdResponsable is not null);

-- Se agrega 'Cancelado' al check de SeguimientoImpedimentos.EstadoNuevo.
SET @nombre_check := (
    SELECT cc.CONSTRAINT_NAME
    FROM information_schema.CHECK_CONSTRAINTS cc
    JOIN information_schema.TABLE_CONSTRAINTS tc
      ON tc.CONSTRAINT_SCHEMA = cc.CONSTRAINT_SCHEMA AND tc.CONSTRAINT_NAME = cc.CONSTRAINT_NAME
    WHERE cc.CONSTRAINT_SCHEMA = DATABASE()
      AND tc.TABLE_NAME = 'SeguimientoImpedimentos'
      AND cc.CHECK_CLAUSE LIKE '%EstadoNuevo%'
    LIMIT 1
);
SET @sql_drop := CONCAT('ALTER TABLE SeguimientoImpedimentos DROP CHECK ', @nombre_check, ';');
PREPARE stmt FROM @sql_drop;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

alter table SeguimientoImpedimentos
  add constraint ck_SeguimientoImpedimentos_EstadoNuevo check (EstadoNuevo in ('Abierto', 'En atención', 'Resuelto', 'Cancelado'));

-- =========================================================
-- 15) Planning Poker: nota obligatoria al cerrar la sesión (Entrega final)
-- =========================================================

alter table SesionesPlanningPoker
  add column Nota varchar(500) null after EstimacionFinal;

-- Sesiones Cerradas de antes de la Entrega final no tenían Nota; se completa con un texto
-- genérico para poder crear el check (editar el texto real a mano es opcional).
update SesionesPlanningPoker
  set Nota = 'Estimación acordada antes de registrar nota de cierre.'
  where Estado = 'Cerrada' and Nota is null;

alter table SesionesPlanningPoker
  add constraint ck_SesionesPlanningPoker_CerradaDocumentada check (Estado <> 'Cerrada' or (EstimacionFinal is not null and Nota is not null));

-- =========================================================
-- 16) Reuniones: evidencia del Daily Scrum y acuerdos de cada reunión (Entrega final)
-- =========================================================

create table EvidenciaDiaria
(
IdEvidencia int auto_increment primary key,
IdReunion int not null,
IdUsuario int not null,
QueHizoAyer varchar(300) not null,
QueHaraHoy varchar(300) not null,
Bloqueo varchar(300) null,
IdImpedimento int null,
Fecha datetime not null default current_timestamp,
constraint uq_EvidenciaDiaria_Reunion_Usuario unique (IdReunion, IdUsuario),
constraint fk_EvidenciaDiaria_IdReunion foreign key (IdReunion) references Reuniones (IdReunion),
constraint fk_EvidenciaDiaria_IdUsuario foreign key (IdUsuario) references Usuarios (IdUsuario),
constraint fk_EvidenciaDiaria_IdImpedimento foreign key (IdImpedimento) references Impedimentos (IdImpedimento)
) engine = InnoDB default charset = utf8mb4;

create table AcuerdosReunion
(
IdAcuerdo int auto_increment primary key,
IdReunion int not null,
Descripcion varchar(300) not null,
IdResponsable int not null,
FechaLimite date not null,
Cumplido boolean not null default false,
FechaCumplimiento datetime null,
constraint fk_AcuerdosReunion_IdReunion foreign key (IdReunion) references Reuniones (IdReunion),
constraint fk_AcuerdosReunion_IdResponsable foreign key (IdResponsable) references Usuarios (IdUsuario)
) engine = InnoDB default charset = utf8mb4;

-- =========================================================
-- 17) ProyectoMiembros.RolProyecto: 'Developer' -> 'Desarrollador' (Entrega final)
-- =========================================================

-- El check de RolProyecto no tenía nombre en el script original, así que su nombre real
-- varía según el servidor (y en algunas bases no llegó a crearse); se busca por el texto
-- del check en vez de pedirlo a mano, y no falla si no existe.
SET @chk := (
  SELECT cc.CONSTRAINT_NAME
  FROM information_schema.CHECK_CONSTRAINTS cc
  JOIN information_schema.TABLE_CONSTRAINTS tc
    ON tc.CONSTRAINT_SCHEMA = cc.CONSTRAINT_SCHEMA AND tc.CONSTRAINT_NAME = cc.CONSTRAINT_NAME
  WHERE tc.TABLE_NAME = 'ProyectoMiembros' AND tc.CONSTRAINT_SCHEMA = DATABASE()
    AND cc.CHECK_CLAUSE LIKE '%RolProyecto%'
  LIMIT 1
);
SET @sql := IF(@chk IS NULL, 'DO 0', CONCAT('ALTER TABLE ProyectoMiembros DROP CHECK ', @chk));
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET SQL_SAFE_UPDATES = 0;
UPDATE ProyectoMiembros SET RolProyecto = 'Desarrollador' WHERE RolProyecto = 'Developer';
SET SQL_SAFE_UPDATES = 1;

ALTER TABLE ProyectoMiembros
  ADD CONSTRAINT ck_ProyectoMiembros_Rol
  CHECK (RolProyecto IN ('Product Owner', 'Scrum Master', 'Desarrollador', 'Stakeholder'));

-- =========================================================
-- 18) TareasBacklog (HU-08, Jesús): tablero Kanban. Ejecutar UNA VEZ.
-- Tareas planificadas de una historia ANTES de comprometerla a un Sprint;
-- independiente de Tareas (HU-07, que vive dentro del Sprint). No altera
-- ninguna tabla existente.
-- =========================================================
create table if not exists TareasBacklog
(
IdTarea int auto_increment primary key,
IdHistoria int not null,
Titulo varchar(150) not null,
Descripcion varchar(500) null,
IdResponsable int null,
PuntosEstimados int not null default 1 check (PuntosEstimados between 1 and 100),
Estado varchar(15) not null default 'Pendiente' check (Estado in ('Pendiente', 'En progreso', 'En revisión', 'Finalizado')),
FechaRegistro datetime not null default current_timestamp,
FechaFinalizacion datetime null,
constraint fk_TareasBacklog_IdHistoria foreign key (IdHistoria) references HistoriasUsuario (IdHistoria) on delete cascade,
constraint fk_TareasBacklog_IdResponsable foreign key (IdResponsable) references Usuarios (IdUsuario),
index ix_TareasBacklog_HistoriaEstado (IdHistoria, Estado)
) engine = InnoDB default charset = utf8mb4;

-- =========================================================
-- Fin de la migración v2 -> v3.
-- Verificar: describe cada tabla nueva/alterada y correr la aplicación
-- apuntando a esta base para confirmar que arranca sin errores.
-- =========================================================
