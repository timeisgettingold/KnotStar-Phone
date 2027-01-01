-- KnotStar Phone. Two apps for the phone in the game that show e621: Knot621 for photos and KnotTube for videos.
-- Mods can't go online, so the phone helper next to this file does that part. Everything here is only what it brought.
local L, S = require("link"), require("screen")
local APPS = {photos = vh.joaat("knotstar_phone_photos"), videos = vh.joaat("knotstar_phone_videos")}
local ICON = {photos = 0xFBC21C2FEC307055, videos = 0xC25D6A6B7CA1E49F}      -- the game's own gallery and camera icons
-- Our own round icons, from the small icons zip. The phone only shows a picture under a name the game knows (kit 14 in the real game: made-up
-- ones stay empty), so they borrow two its home screen doesn't use (seen in kits 14 and 16). Never app_icon_default, other mods' apps have
-- that one, and never app_icon_taxi: one of the game's own apps shows it (kit 16).
-- The file was called knotstar_phone in 0.1.8. That one stops the game, so nothing here may ask for it again.
local OURS = {photos = {0x87940085FB65F439, "knot621", "app_icon_message"}, videos = {0xAF49E54C2E47257E, "knottube", "app_icon_social"}}
local RATE = {["Safe"] = "s", ["Questionable too"] = "q", ["Everything (18+)"] = "e"}
local RING, PER = 48, 15
local cfg = vh.settings({
  {key = "rating", label = "What shows up", default = "Safe", options = {"Safe", "Questionable too", "Everything (18+)"}},
  {key = "volume", label = "Video sound", default = 60, min = 0, max = 100, step = 10},
  {key = "tiles", label = "Both apps on the phone", default = true},
  {key = "icons", label = "Our own icons on the home screen (needs the icons zip)", default = true}}, function() end)
local A = {app = nil, mode = "grid", tags = {photos = "", videos = ""}, sort = "hot", page = 1, sel = 1, posts = {}, state = "loading", only = false}
local faves = {photos = {}, videos = {}}; for kind, id in (vh.read_file("faves.txt") or ""):gmatch("(%a+) (%d+)") do if faves[kind] then table.insert(faves[kind], math.tointeger(tonumber(id))) end end
local function at(t, x) for i, v in ipairs(t) do if v == x then return i end end end
local function lookup(t) local o = {}; for _, v in ipairs(t) do o[v] = true end return o end
local grid, full, film, layer, owner, dirty = {}, nil, nil, nil, nil, true      -- grid: our pictures, made once and filled again and again
local got, one, big, last_poll, shown = {}, nil, false, 0, nil
local function hush() if one and one.sound_id then vh.audio.stop(one.sound_id); one.sound_id = nil end end
local function load_page(page, sel)
  hush(); one, big, got = nil, false, {}; A.mode, A.page, A.sel, A.posts, A.state, A.want = "grid", math.max(1, page), 1, {}, "loading", sel; dirty = true; local tags, sort = A.tags[A.app], A.sort
  if A.only then local f = faves[A.app]; local ids = {}; for i = #f - (A.page - 1) * PER, math.max(1, #f - A.page * PER + 1), -1 do ids[#ids + 1] = f[i] end; if #ids == 0 then A.state = "ok"; L.close() return end; tags, sort = "id:" .. table.concat(ids, ","), "new" end
  L.page(A.app, tags, A.only and 1 or A.page, RATE[cfg.rating] or "s", sort)
end
local function close() if not A.app then return end; hush(); one, big, A.app = nil, false, nil; L.close(); vh.phone.hide(); shown = nil; if owner then vh.input_owner_close(owner); owner = nil end end
local function open(app) if A.app then close() end; A.app, A.only, A.sort = app, false, "hot"; owner = vh.input_owner("KnotStar Phone", ""); load_page(1) end
local function show(i) local p = A.posts[i]; if not p then return end; hush(); A.sel, A.mode = i, "one"; one = {post = p, state = "loading"}; L.open(p.id); dirty = true end
local function search() vh.ask_text("Search " .. S.skin[A.app].name, A.tags[A.app], function(t) if not A.app then return end; A.tags[A.app], A.only = L.clean(t), false; load_page(1) end) end
local function fave() local p = A.posts[A.sel]; if not p then return end; local f = faves[A.app]; local i = at(f, p.id); if i then table.remove(f, i) else f[#f + 1] = p.id end
  local t = {}; for _, kind in ipairs({"photos", "videos"}) do for _, id in ipairs(faves[kind]) do t[#t + 1] = kind .. " " .. id end end; vh.write_file("faves.txt", table.concat(t, "\n") .. "\n"); dirty = true end
local function move(dx, dy) local n = #A.posts
  if A.mode == "one" then local i = A.sel + dx + dy; if A.posts[i] then show(i) end return end
  if dx ~= 0 then local i = A.sel + dx; if A.posts[i] then A.sel = i elseif i > n and n > 0 then load_page(A.page + 1) elseif i < 1 and A.page > 1 then load_page(A.page - 1, PER) end
  else local i = A.sel + dy * 3; if i < 1 then if A.page > 1 then load_page(A.page - 1, PER - 2 + (A.sel - 1) % 3) end elseif i <= n then A.sel = i elseif (A.sel - 1) // 3 < (n - 1) // 3 then A.sel = n elseif n > 0 then load_page(A.page + 1, (A.sel - 1) % 3 + 1) end end; dirty = true end
local DO = {LEFT = function() move(-1, 0) end, RIGHT = function() move(1, 0) end, UP = function() move(0, -1) end, DOWN = function() move(0, 1) end,
  RETURN = function() if A.mode == "grid" then show(A.sel) end end,
  BACK = function() if big then big = false elseif A.mode == "one" then hush(); one = nil; A.mode = "grid"; L.open(0) elseif A.only then A.only = false; load_page(1) else close(); A.shut_at = vh.ticks() end; dirty = true end,
  T = search, F = fave, V = function() A.only = not A.only; load_page(1) end, B = function() if one and one.pic then big = not big end end,
  O = function() if not A.only then A.sort = A.sort == "hot" and "top" or A.sort == "top" and "new" or "hot"; load_page(1) end end}
local PAD = {left = "LEFT", right = "RIGHT", up = "UP", down = "DOWN", a = "RETURN", b = "BACK", y = "T", x = "F", lb = "V", rb = "O", rs = "B"}
local held = {}
local function press(key) if A.app and DO[key] then DO[key]() return true end return false end
-- The phone's own keys work too: Space picks and Ctrl exits. One press counts once, so holding the Space that opened the app doesn't open a post.
-- ViceHook gives Ctrl as a number: 0x11 for either one, with 0xA2 for the left or 0xA3 for the right right behind it.
local SAME = {ESC = "BACK", ESCAPE = "BACK", ["0X1B"] = "BACK", ["0X11"] = "CTRL", ["0XA2"] = "CTRL", ["0XA3"] = "CTRL", CONTROL = "CTRL", LCONTROL = "CTRL", RCONTROL = "CTRL", LCTRL = "CTRL", RCTRL = "CTRL"}; DO.SPACE, DO.CTRL = DO.RETURN, DO.BACK
local HOME_PICK, REMINDERS = 0xE15DE0A1, 0x42AB4B87  -- what phone_select calls a tile picked on the home screen, and the Reminders
local pressed, away = {}, false; A.shut_at = -100000
vh.on_key(function(key, down) key = SAME[key:upper()] or key:upper(); local again = pressed[key]; pressed[key] = down or nil; if not down then return end
  if key == "CTRL" then away = false end
  if A.app and owner and vh.input_is_top(owner) and not vh.asking() and not (again and (key == "SPACE" or key == "CTRL")) then press(key) end end)
-- The phone says phone_select for more than picks, so only the home screen's own item opens our app, and not right after it closed.
-- The Reminders come with an item of their own, whatever key or button opened them. Then our name goes off the screen until you're back.
vh.on("phone_select", function(_, v) if type(v) ~= "table" or A.app then return end; local item = (math.tointeger(v.item) or 0) & 0xFFFFFFFF; away = item == REMINDERS
  if not v.home or item ~= HOME_PICK or vh.ticks() - A.shut_at < 400 then return end; for app, id in pairs(APPS) do if v.focused == id then open(app) end end end)

-- Fills one of our pictures from a file the helper wrote.
local function fill(tex, name, w, h) local d = vh.read_file(name); if not d or #d ~= w * h * 4 then return nil end return vh.pixels(d, w, h, tex) end
local function poll()
  if A.mode == "grid" or A.state == "loading" then local d = L.read("page.txt")
    if d and d.n == L.n and not (A.only and #faves[A.app] == 0) then if d.state ~= A.state then A.state, A.why = d.state, d.why; dirty = true end
      if d.state == "ok" and type(d.posts) == "table" then if #A.posts ~= #d.posts then dirty = true; A.posts = d.posts; A.sel = math.max(1, math.min(A.want or 1, #d.posts)) end
        for i, p in ipairs(d.posts) do if p.ready and not got[i] then local t = fill(grid[i], string.format("t%02d.px", i), 164, 164); if t then grid[i], got[i], dirty = t, t, true; break end end end end end end
  if one and one.state ~= "error" and not (one.app_done) then local d = L.read(A.app == "videos" and "video.txt" or "full.txt")
    if d and d.id == one.post.id then if d.state == "error" then one.state, one.why, dirty = "error", d.why, true
      elseif d.state == "ok" and A.app == "photos" then local t = fill(full, "full.px", d.w, d.h); if t then full = t; one.pic, one.w, one.h, one.state, one.app_done, dirty = t, d.w, d.h, "ok", true, true end
      elseif d.state == "ok" then one.info = d end end end
end
-- Plays a video by the clock. When the helper falls behind, the picture waits for it.
local function play(now) local d = one.info; if not d then return end
  if not one.from then if d.ready < 20 and d.total == 0 then return end; one.from, one.g, one.round = now, -1, -1 end
  local g = math.floor((now - one.from) * d.fps / 1000); if g >= d.ready then g = d.ready - 1; one.from = now - g * 1000 / d.fps end
  local round = d.total > 0 and g // d.total or 0; if round ~= one.round then one.round = round; hush(); if d.sound ~= "" and cfg.volume > 0 then one.sound_id = vh.audio.play(d.sound, {volume = cfg.volume / 100}) end end
  if g ~= one.g then one.g = g; L.frame(g); local t = fill(film, string.format("v%02d.px", g % RING), d.w, d.h); if t then film = t; one.pic, one.w, one.h, one.state, one.frames, dirty = t, d.w, d.h, "ok", (one.frames or 0) + 1, true end end
  local long = d.total > 0 and d.total or (one.post.len or 0) * d.fps; one.at = long > 0 and math.min(1, (d.total > 0 and g % d.total or g) / long) or 0
end
local function draw(name) layer = vh.layer_begin(layer) or layer; if name then S.name(name) elseif A.mode == "one" then S.one({app = A.app, post = one.post, pic = one.pic, w = one.w, h = one.h, state = one.state, why = one.why, fave = at(faves[A.app], one.post.id) ~= nil, at = one.at})
  else S.grid({app = A.app, tags = A.tags[A.app], sort = A.sort, page = A.page, state = A.state, why = A.why, posts = A.posts, sel = A.sel, pics = got, faves = lookup(faves[A.app]), only = A.only, helper = L.on}) end; vh.layer_end(); vh.phone.show(layer) end

-- The key that closed our app stays away from the phone until it's up, or Ctrl would put the phone away with it.
local function let_go(now) if now - A.shut_at > 1500 then return end; local p = vh.pad(); held.b = p and p.b or false; if now - A.shut_at < 150 or pressed.BACK or pressed.CTRL or held.b then vh.block_input("keyboard"); vh.block_input("pad") end end

local tiles, was_on, rating, round
-- The game's mod loader may still be busy when we start, so this asks again for two minutes.
local look = {next = 0, till = vh.ticks() + 120000}
-- Does this version of the game have both names? Without one the tile would be empty, so then the game's own icons stay.
local function borrowed() for _, o in pairs(OURS) do local id, why = vh.texture("game-picture:" .. o[3]); if not id then return false, why end end return true end
local function icons(now)
  if round and not cfg.icons then for _, o in pairs(OURS) do vh.ui_picture_restore(o[1]) end; round, tiles, look.till = false, nil, now + 120000 return end
  if round or not cfg.icons or now < look.next or now > look.till then return end; local ok, why = vh.picture_dictionary("knotstar_home"); look.next = now + (why == "loading" and 100 or 5000)
  if ok then ok, why = borrowed(); if why == "pending" then look.next = now + 100 elseif why == "no such picture" then look.till = 0; vh.log("this game has no " .. OURS.photos[3] .. " or " .. OURS.videos[3] .. ", so the tiles keep the game's icons") end end
  if ok then round = vh.ui_picture_swap(OURS.photos[1], "knotstar_home", OURS.photos[2]) and vh.ui_picture_swap(OURS.videos[1], "knotstar_home", OURS.videos[2]) or false; if round then tiles = nil end end
end
vh.on_frame(function()
  local now = vh.ticks(); if cfg.tiles then icons(now) end; if tiles ~= cfg.tiles then tiles = cfg.tiles; for app, id in pairs(APPS) do if tiles then vh.phone_app_add(id, round and OURS[app][1] or ICON[app]) else vh.phone_app_remove(id) end end; if not tiles then close() end end
  if not tiles then return end; local up = vh.phone.is_open()
  if not A.app then let_go(now); local f = up and vh.phone.selected_app() or nil; local name = f == APPS.photos and "photos" or f == APPS.videos and "videos" or nil; if not name then away = false elseif away then name = nil end
    if name ~= shown then shown = name; if name then draw(name) else vh.phone.hide() end end; L.step(now, false) return end
  if not up then close() return end
  if rating ~= cfg.rating then local first = rating == nil; rating = cfg.rating; if not first then load_page(1) end end
  local top = vh.input_is_top(owner) and not vh.asking(); if top then vh.block_input("keyboard"); vh.block_input("pad"); local p = vh.pad(); for b, key in pairs(PAD) do local d = p and p[b] or false; if d and not held[b] then held[b] = true; press(key); if not A.app then return end end; held[b] = d end end
  if now - last_poll >= 60 then last_poll = now; poll() end; if one and A.app == "videos" then play(now) end
  L.step(now, A.app == "videos" and one ~= nil); if L.on ~= was_on then was_on, dirty = L.on, true end
  if dirty then dirty = false; draw() end; if big and one then local sw, sh = vh.screen(); S.big({app = A.app, post = one.post, pic = one.pic, w = one.w, h = one.h, at = one.at}, sw or 16, sh or 9) end
end)
vh.on_unload(function() hush(); L.close(); L.step(1e12, false) end)
vh.exports.open = function(app) if not APPS[app] or not vh.phone.is_open() then return false end; open(app) return true end
vh.exports.press = press
vh.exports.search = function(t) if not A.app then return false end; A.tags[A.app], A.only = L.clean(t), false; load_page(1) return true end
vh.exports.state = function() return {app = A.app, name = not A.app and shown or nil, mode = A.mode, state = A.state, posts = #A.posts, sel = A.sel, page = A.page, pics = #got, helper = L.on, one = one and one.state, why = one and one.why or A.why, frame = one and one.g, frames = one and one.frames, big = big, only = A.only, sort = A.sort, tags = A.app and A.tags[A.app], faves = #faves.photos + #faves.videos, sound = one ~= nil and one.sound_id ~= nil} end
local page = vh.page(vh.mod.name)
for _, line in ipairs({"Two apps on the phone: Knot621 for photos, KnotTube for videos", "Both show e621.net. Start \"Start the phone helper\" in this mod's folder first", "Arrows: move   Space or Enter: open   Ctrl or Backspace: back   B: big", "T: search   O: hot, best or newest   F: give a heart   V: your faves", "Only safe art shows up until you change it", "Anything tagged as underage never shows up, whatever you pick",
  "Your searches go to e621 without your name. Hearts stay on this PC", "All art belongs to its artists. Their names are under every picture"}) do page:info(line) end
