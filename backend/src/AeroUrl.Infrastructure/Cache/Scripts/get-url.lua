-- Reads a cached URL. Runs atomically in Redis.
-- KEYS[1]: url:{shortCode}.
-- ARGV[1]: time to live in milliseconds for a found URL.
-- ARGV[2]: the "not found" mark.
-- Returns the stored value, or nil.

local value = redis.call('GET', KEYS[1])

-- A real URL gets its time to live renewed; the "not found" mark keeps its short one.
if value and value ~= ARGV[2] then
    redis.call('PEXPIRE', KEYS[1], ARGV[1])
end

return value
