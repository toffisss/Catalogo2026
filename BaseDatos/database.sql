-- =====================================================================
--  Catálogo de videojuegos · Script completo de la base de datos
--  Práctica 3: tabla Usuarios (login)
--  Práctica 4: tablas Juegos, Carrito (relación usuario-juego),
--              Pedidos y Pedido_Lineas (histórico al finalizar la compra)
--  Se puede ejecutar varias veces: borra y vuelve a crear todo.
-- =====================================================================

-- 1. Base de datos
CREATE DATABASE IF NOT EXISTS catalogo2026
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_spanish_ci;

USE catalogo2026;

-- Se borran primero las tablas hijas (las que tienen claves ajenas)
DROP TABLE IF EXISTS Pedido_Lineas;
DROP TABLE IF EXISTS Pedidos;
DROP TABLE IF EXISTS Carrito;
DROP TABLE IF EXISTS Juegos;
DROP TABLE IF EXISTS Usuarios;

-- 2. Tabla Usuarios (Práctica 3)
--    nombre_usuario es UNIQUE: no admite duplicados
CREATE TABLE Usuarios (
    id              INT          NOT NULL AUTO_INCREMENT,
    nombre_usuario  VARCHAR(50)  NOT NULL,
    password        VARCHAR(100) NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT uq_usuarios_nombre UNIQUE (nombre_usuario)
);

-- 3. Tabla Juegos (Práctica 4): lo que pinta el componente TarjetaJuego
--    imagen = nombre del archivo dentro de la carpeta Imagenes del proyecto
CREATE TABLE Juegos (
    id          INT           NOT NULL AUTO_INCREMENT,
    titulo      VARCHAR(100)  NOT NULL,
    plataforma  VARCHAR(30)   NOT NULL,
    genero      VARCHAR(50)   NOT NULL,
    precio      DECIMAL(6,2)  NOT NULL,
    imagen      VARCHAR(100)  NULL,
    descripcion VARCHAR(400)  NULL,
    PRIMARY KEY (id),
    CONSTRAINT uq_juegos_titulo UNIQUE (titulo),
    CONSTRAINT ck_juegos_precio CHECK (precio >= 0)
);

-- 4. Tabla Carrito (Práctica 4): relación N:M entre Usuarios y Juegos.
--    La clave primaria compuesta impide añadir dos veces el mismo juego.
--    ON DELETE CASCADE: si se borra un usuario o un juego, se limpian sus filas.
CREATE TABLE Carrito (
    usuario_id    INT      NOT NULL,
    juego_id      INT      NOT NULL,
    fecha_alta    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (usuario_id, juego_id),
    CONSTRAINT fk_carrito_usuario FOREIGN KEY (usuario_id) REFERENCES Usuarios(id) ON DELETE CASCADE,
    CONSTRAINT fk_carrito_juego   FOREIGN KEY (juego_id)   REFERENCES Juegos(id)   ON DELETE CASCADE
);

-- 5. Pedidos y líneas (opcional en la práctica): al finalizar la compra, el
--    carrito (temporal) se vuelca aquí (histórico) y se vacía.
--    precio_unitario guarda el precio de ese momento aunque luego cambie.
CREATE TABLE Pedidos (
    id          INT           NOT NULL AUTO_INCREMENT,
    usuario_id  INT           NOT NULL,
    fecha       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    total       DECIMAL(8,2)  NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT fk_pedidos_usuario FOREIGN KEY (usuario_id) REFERENCES Usuarios(id) ON DELETE CASCADE
);

CREATE TABLE Pedido_Lineas (
    pedido_id        INT          NOT NULL,
    juego_id         INT          NOT NULL,
    precio_unitario  DECIMAL(6,2) NOT NULL,
    PRIMARY KEY (pedido_id, juego_id),
    CONSTRAINT fk_lineas_pedido FOREIGN KEY (pedido_id) REFERENCES Pedidos(id) ON DELETE CASCADE,
    CONSTRAINT fk_lineas_juego  FOREIGN KEY (juego_id)  REFERENCES Juegos(id)
);

-- 6. Datos de prueba
INSERT INTO Usuarios (nombre_usuario, password) VALUES
    ('admin',    '1234'),
    ('alumno',   'dam2026'),
    ('profesor', 'prof123');

INSERT INTO Juegos (titulo, plataforma, genero, precio, imagen, descripcion) VALUES
    ('Anime Fighters',           'PC',     'Lucha',               29.99, 'juego1.jpg',         'Combates por equipos con personajes de estilo anime.'),
    ('Minecraft',                'PC',     'Sandbox',             26.95, 'juego2.jpg',         'Construye, explora y sobrevive en un mundo de bloques.'),
    ('Super Mario Bros. Wonder', 'Switch', 'Plataformas',         59.99, 'juego3.jpg',         'Mario vuelve a las plataformas 2D con las flores maravilla.'),
    ('Hollow Knight',            'PC',     'Metroidvania',        14.99, 'hollow_knight.jpg',  'Explora el reino en ruinas de Hallownest.'),
    ('Stardew Valley',           'PC',     'Simulación',          13.99, 'stardew_valley.jpg', 'Hereda la granja de tu abuelo y empieza una nueva vida.'),
    ('Hades II',                 'PC',     'Roguelike',           29.50, 'hades_ii.jpg',       'Melinoë se enfrenta al Titán del Tiempo.'),
    ('Elden Ring',               'PS5',    'Rol · Acción',        59.99, 'elden_ring.jpg',     'Mundo abierto de fantasía oscura en las Tierras Intermedias.'),
    ('Baldur''s Gate 3',         'PC',     'Rol',                 59.99, 'baldurs_gate_3.jpg', 'Rol por turnos basado en Dungeons & Dragons.'),
    ('Cyberpunk 2077',           'Xbox',   'Rol · Acción',        59.99, 'cyberpunk_2077.jpg', 'Mercenario en Night City, una megalópolis del futuro.'),
    ('It Takes Two',             'PS5',    'Cooperativo',         39.99, 'it_takes_two.jpg',   'Aventura cooperativa para dos jugadores.'),
    ('Rocket League',            'PC',     'Deportes',             0.00, 'rocket_league.jpg',  'Fútbol con coches propulsados por cohetes. Gratuito.'),
    ('Celeste',                  'Switch', 'Plataformas',         19.99, 'celeste.jpg',        'Ayuda a Madeline a escalar la montaña Celeste.'),
    ('Portal 2',                 'PC',     'Puzles',               9.75, 'portal_2.jpg',       'Resuelve puzles con la pistola de portales.');

-- 7. Usuario de MySQL para la aplicación (solo los permisos que necesita)
CREATE USER IF NOT EXISTS 'catalogo_app'@'localhost' IDENTIFIED BY 'Catalogo2026!';
GRANT SELECT, INSERT         ON catalogo2026.Usuarios      TO 'catalogo_app'@'localhost';
GRANT SELECT                 ON catalogo2026.Juegos        TO 'catalogo_app'@'localhost';
GRANT SELECT, INSERT, DELETE ON catalogo2026.Carrito       TO 'catalogo_app'@'localhost';
GRANT SELECT, INSERT         ON catalogo2026.Pedidos       TO 'catalogo_app'@'localhost';
GRANT SELECT, INSERT         ON catalogo2026.Pedido_Lineas TO 'catalogo_app'@'localhost';
FLUSH PRIVILEGES;

-- 8. Comprobación
SELECT * FROM Usuarios;
SELECT id, titulo, plataforma, precio FROM Juegos;
