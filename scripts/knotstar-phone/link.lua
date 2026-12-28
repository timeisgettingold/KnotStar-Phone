-- Talks to the helper through files in this mod's folder: we write ask.txt, it answers with page.txt, full.txt, video.txt and pictures.
local L = {n = 0, on = false}
local ask = {view = "", tags = "", page = 1, rating = "s", sort = "hot", open = 0, frame = 0}
local alive, wrote, sent, beat, beat_at, looked = 0, -1e9, "", nil, -1e9, -1e9
local function send(now) alive = alive + 1; local t = {"alive=" .. alive, "n=" .. L.n}; for _, k in ipairs({"view", "tags", "page", "rating", "sort", "open", "frame"}) do t[#t + 1] = k .. "=" .. tostring(ask[k]) end; vh.write_file("ask.txt", table.concat(t, "\n") .. "\nend\n"); wrote = now end
-- Small answers as a table, nil while there's none.
function L.read(name) local t = vh.read_file(name); local d = t and vh.json.decode(t); return type(d) == "table" and d or nil end
function L.page(view, tags, page, rating, sort) L.n = L.n + 1; ask.view, ask.tags, ask.page, ask.rating, ask.sort, ask.open, ask.frame = view, tags, page, rating, sort, 0, 0; sent = "" end
function L.open(id) ask.open, ask.frame = id, 0; sent = "" end
function L.frame(g) ask.frame = g end
function L.close() L.page("", "", 1, "s", "hot") end
-- What you type, kept to what a search can have in it.
function L.clean(text) text = tostring(text or ""):lower():gsub("[^%w_:()~*/.,<>=!'&+ -]", ""):gsub("%s+", " "):gsub("^ ", ""):gsub(" $", ""); return text:sub(1, 120) end
function L.step(now, busy)
  local what = L.n .. " " .. ask.open; if what ~= sent then sent = what; send(now) elseif now - wrote > (busy and 250 or 20000) then send(now) end
  if now - looked > 500 and ask.view ~= "" then looked = now; local b = vh.read_file("helper.txt"); if b and b ~= beat then beat, beat_at = b, now end; L.on = now - beat_at < 6000 end
end
return L
