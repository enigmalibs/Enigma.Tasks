-- Enigma.Tasks: the tables of the remote PostgreSQL database, schema version 2.
--
-- Run it once, in an empty database, as the user the application will connect as: that user then owns the
-- tables, and needs no other right. It is plain SQL, for a provider's SQL editor or for psql:
--
--     psql -v ON_ERROR_STOP=1 -f create-database.sql "<connection string>"
--
-- A provider such as Neon or Supabase has already made the database. On a server of your own, make the user
-- and the database first, in psql, as an administrator. \password asks for the password and sends it hashed,
-- so that it is written neither in a file nor in the server's log:
--
--     CREATE ROLE enigma_tasks LOGIN;
--     \password enigma_tasks
--     CREATE DATABASE enigma_tasks OWNER enigma_tasks ENCODING 'UTF8' TEMPLATE template0;
--
-- It is all or nothing, and never drops anything: run a second time, it fails on the first table and changes
-- nothing.
--
-- A database that holds the tables of an earlier version is not converted. To start again from nothing,
-- drop them first:
--
--     DROP TABLE IF EXISTS items, categories, list_members, lists, users, schema_version CASCADE;
--
-- The tables are those of the local database (SqliteDatabase.cs), without the one that remembers which files
-- a machine has imported. A test compares the two: change them together.

BEGIN;

-- Who the lists and the catalogs belong to. The key is the name as it is compared: trimmed and in lower case.
CREATE TABLE users (
    id       text NOT NULL PRIMARY KEY,
    name     text NOT NULL,
    name_key text NOT NULL UNIQUE
);

-- The lists and, by their kind, the catalogs: both are owned and shared the same way.
CREATE TABLE lists (
    id       text    NOT NULL PRIMARY KEY,
    kind     text    NOT NULL CHECK (kind IN ('list', 'catalog')),
    name     text    NOT NULL,
    owner_id text    NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    version  integer NOT NULL
);

CREATE INDEX ix_lists_owner ON lists (owner_id);

-- Who else sees a list or a catalog, its owner aside.
CREATE TABLE list_members (
    list_id text NOT NULL REFERENCES lists (id) ON DELETE CASCADE,
    user_id text NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    PRIMARY KEY (list_id, user_id)
);

CREATE INDEX ix_list_members_user ON list_members (user_id);

CREATE TABLE categories (
    list_id  text    NOT NULL REFERENCES lists (id) ON DELETE CASCADE,
    id       text    NOT NULL,
    position integer NOT NULL,
    name     text    NOT NULL,
    PRIMARY KEY (list_id, id)
);

CREATE TABLE items (
    list_id     text    NOT NULL,
    id          text    NOT NULL,
    category_id text    NOT NULL,
    position    integer NOT NULL,
    text        text    NOT NULL,
    done        boolean NOT NULL,
    PRIMARY KEY (list_id, id),
    FOREIGN KEY (list_id, category_id) REFERENCES categories (list_id, id) ON DELETE CASCADE
);

CREATE INDEX ix_items_category ON items (list_id, category_id);

-- What SQLite keeps in its user_version. The primary key only accepts true, so there is one row at most.
CREATE TABLE schema_version (
    only_row boolean NOT NULL DEFAULT true PRIMARY KEY CHECK (only_row),
    version  integer NOT NULL
);

INSERT INTO schema_version (version) VALUES (2);

-- Some providers, Supabase among them, serve the tables of the public schema through a web API. With row-level
-- security on and no policy, nobody but the owner sees or changes a row.
ALTER TABLE users          ENABLE ROW LEVEL SECURITY;
ALTER TABLE lists          ENABLE ROW LEVEL SECURITY;
ALTER TABLE list_members   ENABLE ROW LEVEL SECURITY;
ALTER TABLE categories     ENABLE ROW LEVEL SECURITY;
ALTER TABLE items          ENABLE ROW LEVEL SECURITY;
ALTER TABLE schema_version ENABLE ROW LEVEL SECURITY;

COMMIT;
