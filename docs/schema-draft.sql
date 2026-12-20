CREATE EXTENSION IF NOT EXISTS citext;

CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    username CITEXT UNIQUE NOT NULL CHECK (LENGTH(username) BETWEEN 3 AND 50),
    email CITEXT UNIQUE NOT NULL CHECK (LENGTH(email) BETWEEN 3 AND 100),
    password_hash TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    email_verified_at TIMESTAMPTZ
    
);

CREATE TABLE refresh_tokens (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL,
    token_hash TEXT UNIQUE NOT NULL CHECK (LENGTH(token_hash) = 44),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    session_started_at TIMESTAMPTZ NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    revoked_at TIMESTAMPTZ,
    replaced_by_id UUID,

    CONSTRAINT fk_refresh_user_id
        FOREIGN KEY (user_id)
        REFERENCES users(id)
        ON DELETE CASCADE,

    CONSTRAINT fk_replaced_by_id 
        FOREIGN KEY (replaced_by_id) 
        REFERENCES refresh_tokens(id)
        ON DELETE SET NULL
);

CREATE TABLE verification_tokens (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL,
    token_hash TEXT UNIQUE NOT NULL CHECK (LENGTH(token_hash) = 44),
    purpose TEXT NOT NULL,
    email CITEXT NOT NULL CHECK (LENGTH(email) BETWEEN 3 AND 100),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    expires_at TIMESTAMPTZ NOT NULL,
    used_at TIMESTAMPTZ,

    CONSTRAINT fk_verification_tokens_user
        FOREIGN KEY (user_id)
        REFERENCES users(id)
        ON DELETE CASCADE,
    
    CONSTRAINT chk_purpose_states CHECK
        (purpose IN ('email_verification', 'password_reset'))
);

CREATE INDEX idx_refresh_user_id ON refresh_tokens(user_id);
CREATE INDEX idx_verification_user_id ON verification_tokens(user_id);

-- Index tracks current verification token
CREATE INDEX idx_verification_user_purpose_active
    ON verification_tokens(user_id, purpose)
    WHERE used_at IS NULL;

-- Index aids clearing squatters
CREATE INDEX idx_users_unverified_created_at
    ON users(created_at)
    WHERE email_verified_at IS NULL;

