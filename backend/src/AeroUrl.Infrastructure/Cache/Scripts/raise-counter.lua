-- Raises the counter to ARGV[1]. Never lowers it.
local current = tonumber(redis.call('GET', KEYS[1]) or '0')

if tonumber(ARGV[1]) > current then
    redis.call('SET', KEYS[1], ARGV[1])
end
