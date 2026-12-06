CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE EXTENSION IF NOT EXISTS citext;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE TABLE users (
        id uuid NOT NULL,
        username citext NOT NULL,
        email citext NOT NULL,
        password_hash text NOT NULL,
        display_name character varying(100) NOT NULL,
        avatar_url text,
        is_active boolean NOT NULL DEFAULT TRUE,
        last_seen_at timestamp with time zone,
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone NOT NULL,
        CONSTRAINT pk_users PRIMARY KEY (id),
        CONSTRAINT ck_users_username CHECK (username ~ '^[A-Za-z0-9_.]{3,32}$')
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE TABLE conversations (
        id uuid NOT NULL,
        type smallint NOT NULL,
        name character varying(100),
        direct_key character varying(80),
        created_by uuid,
        created_at timestamp with time zone NOT NULL,
        last_message_at timestamp with time zone,
        CONSTRAINT pk_conversations PRIMARY KEY (id),
        CONSTRAINT ck_conversations_direct_key CHECK ((type = 1 AND direct_key IS NOT NULL) OR (type = 2 AND direct_key IS NULL)),
        CONSTRAINT ck_conversations_type CHECK (type IN (1, 2)),
        CONSTRAINT fk_conversations_users_created_by FOREIGN KEY (created_by) REFERENCES users (id) ON DELETE SET NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE TABLE refresh_tokens (
        id uuid NOT NULL,
        user_id uuid NOT NULL,
        token_hash text NOT NULL,
        expires_at timestamp with time zone NOT NULL,
        created_at timestamp with time zone NOT NULL,
        created_by_ip inet,
        user_agent character varying(512),
        revoked_at timestamp with time zone,
        replaced_by_id uuid,
        CONSTRAINT pk_refresh_tokens PRIMARY KEY (id),
        CONSTRAINT fk_refresh_tokens_refresh_tokens_replaced_by_id FOREIGN KEY (replaced_by_id) REFERENCES refresh_tokens (id) ON DELETE SET NULL,
        CONSTRAINT fk_refresh_tokens_users_user_id FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE TABLE messages (
        id bigint GENERATED ALWAYS AS IDENTITY,
        conversation_id uuid NOT NULL,
        sender_id uuid,
        type smallint NOT NULL,
        content text NOT NULL,
        created_at timestamp with time zone NOT NULL,
        deleted_at timestamp with time zone,
        CONSTRAINT pk_messages PRIMARY KEY (id),
        CONSTRAINT ck_messages_content_length CHECK (char_length(content) <= 4000),
        CONSTRAINT fk_messages_conversations_conversation_id FOREIGN KEY (conversation_id) REFERENCES conversations (id) ON DELETE CASCADE,
        CONSTRAINT fk_messages_users_sender_id FOREIGN KEY (sender_id) REFERENCES users (id) ON DELETE SET NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE TABLE conversation_members (
        conversation_id uuid NOT NULL,
        user_id uuid NOT NULL,
        role smallint NOT NULL,
        joined_at timestamp with time zone NOT NULL,
        last_read_message_id bigint,
        CONSTRAINT pk_conversation_members PRIMARY KEY (conversation_id, user_id),
        CONSTRAINT fk_conversation_members_conversations_conversation_id FOREIGN KEY (conversation_id) REFERENCES conversations (id) ON DELETE CASCADE,
        CONSTRAINT fk_conversation_members_messages_last_read_message_id FOREIGN KEY (last_read_message_id) REFERENCES messages (id) ON DELETE SET NULL,
        CONSTRAINT fk_conversation_members_users_user_id FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_conversation_members_last_read_message_id ON conversation_members (last_read_message_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_conversation_members_user_id ON conversation_members (user_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_conversations_created_by ON conversations (created_by);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_conversations_direct_key ON conversations (direct_key);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_messages_conversation_id_id_desc ON messages (conversation_id, id DESC);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_messages_sender_id ON messages (sender_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_refresh_tokens_replaced_by_id ON refresh_tokens (replaced_by_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_refresh_tokens_token_hash ON refresh_tokens (token_hash);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE INDEX ix_refresh_tokens_user_id ON refresh_tokens (user_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_users_email ON users (email);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_users_username ON users (username);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261205100806_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" (migration_id, product_version)
    VALUES ('20261205100806_InitialCreate', '10.0.15');
    END IF;
END $EF$;
COMMIT;

