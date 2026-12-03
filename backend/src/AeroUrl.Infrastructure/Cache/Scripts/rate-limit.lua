-- Fixed window rate limit for one client. Runs atomically in Redis.
-- KEYS[1]: counter key of the client.
-- ARGV[1]: window length in milliseconds.
-- Returns { count in this window, milliseconds until the window ends }.

local count = redis.call('INCR', KEYS[1])

-- First request of the window: the key starts to expire.
if count == 1 then
    redis.call('PEXPIRE', KEYS[1], ARGV[1])
end

local ttl = redis.call('PTTL', KEYS[1])

-- Safety net: a key without TTL would block the client forever.
if ttl < 0 then
    redis.call('PEXPIRE', KEYS[1], ARGV[1])
    ttl = tonumber(ARGV[1])
end

return { count, ttl }
