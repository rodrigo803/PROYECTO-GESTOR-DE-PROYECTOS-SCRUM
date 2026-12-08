-- Persona 1 · HU-04/HU-08 · Ejecutar UNA VEZ sobre la base de datos existente.
-- Las tareas de una historia pueden crearse ANTES de asociar la historia a un Sprint.
-- No elimina ni modifica Tareas (HU-07) ni otras tablas del equipo.
create table if not exists TareasBacklog
(
  IdTarea int auto_increment primary key,
  IdHistoria int not null,
  Titulo varchar(150) not null,
  Descripcion varchar(500) null,
  IdResponsable int null,
  PuntosEstimados int not null default 1,
  Estado varchar(15) not null default 'Pendiente',
  FechaRegistro datetime not null default current_timestamp,
  FechaFinalizacion datetime null,
  constraint ck_TareasBacklog_Puntos check (PuntosEstimados between 1 and 100),
  constraint ck_TareasBacklog_Estado check (Estado in ('Pendiente', 'En progreso', 'En revisión', 'Finalizado')),
  constraint fk_TareasBacklog_IdHistoria foreign key (IdHistoria) references HistoriasUsuario(IdHistoria) on delete cascade,
  constraint fk_TareasBacklog_IdResponsable foreign key (IdResponsable) references Usuarios(IdUsuario),
  index ix_TareasBacklog_HistoriaEstado (IdHistoria, Estado)
) engine = InnoDB default charset = utf8mb4
