-- What the two apps look like. The phone's screen is 512 x 1024, and everything here is in those pixels.
local S = {}
local W, H = 512, 1024
local SKIN = {photos = {name = "Knot621", sub = "photos", back = 0x0F1B33FF, bar = 0x01549BFF, light = 0xFDBA31FF}, videos = {name = "KnotTube", sub = "videos", back = 0x1B0E1EFF, bar = 0x8E1E5CFF, light = 0xFF8AC2FF}}
local WHITE, DIM = 0xF6F8FFFF, 0xF6F8FF99
local function rect(x, y, w, h, c) vh.draw.rect(x / W, y / H, w / W, h / H, c) end
local function text(t, x, y, size, c, align) vh.draw.text(t, x / W, y / H, size / H, c, align or 0) end
local function cut(t, n) t = tostring(t or ""); if utf8.len(t) and utf8.len(t) > n then return t:sub(1, utf8.offset(t, n) - 1) .. "..." end return t end
local function clock(s) s = math.floor(s + 0.5); return string.format("%d:%02d", s // 60, s % 60) end
S.cut, S.clock, S.skin = cut, clock, SKIN
-- Our own icons. Without its picture, an app just shows its name.
local ICON = {photos = vh.texture("icon-photos.png"), videos = vh.texture("icon-videos.png")}
local function icon(app, x, y, size) if ICON[app] then vh.draw.image(ICON[app], x / W, y / H, size / W, size / H) return size end return 0 end
function S.cell(i) return ((i - 1) % 3) * 174, 112 + ((i - 1) // 3) * 173 end
local function frame(x, y, w, h, t, c) rect(x, y, w, t, c); rect(x, y + h - t, w, t, c); rect(x, y, t, h, c); rect(x + w - t, y, t, h, c) end
local function heart(x, y, c) text("\u{2665}", x, y, 24, c, 1) end
-- o: app, tags, sort, page, state, why, posts, sel, pics, faves (id -> true), only (looking at faves), helper
function S.grid(o)
  local k = SKIN[o.app]; rect(0, 0, W, H, k.back); rect(0, 0, W, 104, k.bar); local far = icon(o.app, 14, 32, 40); text(k.name, far > 0 and 64 or 16, 34, 36, WHITE); text(o.only and "Your faves" or o.sort == "hot" and "Hot" or o.sort == "top" and "Best ever" or "Newest", W - 16, 42, 24, k.light, 2); text(o.tags ~= "" and not o.only and cut(o.tags, 44) or o.only and "Everything you gave a heart" or "T to search", 16, 74, 20, DIM); if o.page > 1 then text("page " .. o.page, W - 16, 74, 20, DIM, 2) end
  local say; if not o.helper then say = {"Can't go online", "Start \"Start the phone helper\"", "in this mod's folder"} elseif o.state == "loading" then say = {"Sniffing around..."} elseif o.state == "never" then say = {"Nope.", "That never shows up here"} elseif o.state == "error" then say = {"Something broke", cut(o.why, 40)} elseif #o.posts == 0 then say = {o.only and "No faves yet" or "Nothing here", o.only and "F gives one a heart" or "Try other tags"} end
  if say then for i, l in ipairs(say) do text(l, W / 2, 440 + i * 40, i == 1 and 36 or 24, i == 1 and WHITE or DIM, 1) end
  else for i, p in ipairs(o.posts) do local x, y = S.cell(i); rect(x, y, 164, 164, 0xFFFFFF10); if o.pics[i] then vh.draw.image(o.pics[i], x / W, y / H, 164 / W, 164 / H) end
      if o.app == "videos" and p.len and p.len > 0 then rect(x + 96, y + 136, 64, 24, 0x000000B0); text(clock(p.len), x + 154, y + 137, 20, WHITE, 2) end
      if o.faves[p.id] then heart(x + 20, y + 6, 0xFF5A8AFF) end end
    local p = o.posts[o.sel]; if p then local x, y = S.cell(o.sel); frame(x, y, 164, 164, 5, k.light); rect(0, 978, W, 46, k.bar); text(p.artist ~= "" and "by " .. cut(p.artist, 32) or "artist unknown", 16, 988, 22, WHITE); text(tostring(p.score), W - 16, 988, 22, k.light, 2) end end
end
-- Where a picture of w x h fits into a box, all in the box's own units.
function S.fit(w, h, bw, bh) local s = math.min(bw / w, bh / h); return (bw - w * s) / 2, (bh - h * s) / 2, w * s, h * s end
-- o: app, post, pic, w, h, state, why, fave, at (0 to 1, videos), big
function S.one(o)
  local k = SKIN[o.app]; rect(0, 0, W, H, 0x06070BFF); local p = o.post
  if o.pic then local x, y, w, h = S.fit(o.w, o.h, W, 800); vh.draw.image(o.pic, x / W, (90 + y) / H, w / W, h / H) else text(o.state == "error" and "Couldn't get this one" or "Coming...", W / 2, 460, 32, WHITE, 1); if o.state == "error" then text(cut(o.why, 40), W / 2, 505, 22, DIM, 1) end end
  if o.at then rect(16, 902, W - 32, 6, 0xFFFFFF30); rect(16, 902, (W - 32) * o.at, 6, k.light) end
  rect(0, 924, W, 100, k.back); text(p.artist ~= "" and "by " .. cut(p.artist, 30) or "artist unknown", 16, 934, 28, WHITE); text("e621.net/posts/" .. p.id, 16, 972, 20, DIM); text(tostring(p.score), W - 16, 938, 24, k.light, 2); if o.fave then heart(W - 32, 966, 0xFF5A8AFF) end
end
-- The name under our tile while it has focus. The rest stays see-through.
function S.name(app) local k = SKIN[app]; rect(106, 936, 300, 60, k.bar); local far = icon(app, 114, 942, 48); text(k.name, far > 0 and W / 2 + 28 or W / 2, 948, 32, WHITE, 1) end
-- Big, over the whole game. sw and sh are the window's size.
function S.big(o, sw, sh) vh.draw.rect(0, 0, 1, 1, 0x000000D8); if o.pic then local x, y, w, h = S.fit(o.w, o.h, sw, sh * 0.92); vh.draw.image(o.pic, x / sw, y / sh, w / sw, h / sh) end
  vh.draw.text((o.post.artist ~= "" and "by " .. cut(o.post.artist, 60) or "artist unknown") .. "   B: back to the phone", 0.5, 0.945, 0.024, WHITE, 1); if o.at then vh.draw.rect(0.2, 0.93, 0.6, 0.004, 0xFFFFFF30); vh.draw.rect(0.2, 0.93, 0.6 * o.at, 0.004, SKIN[o.app].light) end end
return S
