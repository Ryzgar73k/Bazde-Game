/**
 * Bazde-Game Cloudflare Worker — PlayFab Progression Leaderboards Proxy
 *
 * Secrets:
 *   PLAYFAB_TITLE_ID
 *   PLAYFAB_SECRET_KEY
 *
 * POST /submit?level=N
 * Header: X-EntityToken: <player EntityToken>
 * Body: { timeMs, score, overallTimeMs, suns, totalSuns, deaths }
 *
 * GET /leaderboard?level=N&mode=time|score|overall&limit=20
 * Header: X-EntityToken: <player EntityToken>
 *
 * Level_NN_Time: standalone Progression Leaderboard (/Leaderboard/UpdateLeaderboardEntries)
 * Overall_Time: linked Progression Statistic (/Statistic/UpdateStatistics) -> Progression Leaderboard
 */

const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type, X-EntityToken",
  "Content-Type": "application/json; charset=utf-8",
};

const LEADERBOARD_CACHE_TTL_MS = 60 * 1000;
const leaderboardCache = new Map();

let cachedTitleToken = null;

function jsonResponse(data, status = 200) {
  return new Response(JSON.stringify(data), {
    status,
    headers: CORS_HEADERS,
  });
}

async function playfabRequest(titleId, path, body, headers = {}) {
  const response = await fetch(`https://${titleId}.playfabapi.com${path}`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      ...headers,
    },
    body: JSON.stringify(body),
  });

  const text = await response.text();
  let json;

  try {
    json = text ? JSON.parse(text) : {};
  } catch {
    throw new Error(`${path}: PlayFab geçersiz yanıt döndürdü (HTTP ${response.status})`);
  }

  if (!response.ok || (json.code != null && json.code !== 200)) {
    const message = json.errorMessage || json.error || `PlayFab HTTP ${response.status}`;
    const code = json.errorCode ?? json.code ?? "";
    throw new Error(`${path}: ${message}${code !== "" ? ` [${code}]` : ""}`);
  }

  return json.data ?? json;
}

async function getTitleEntityToken(titleId, secretKey) {
  const now = Date.now();

  if (
    cachedTitleToken &&
    cachedTitleToken.titleId === titleId &&
    cachedTitleToken.expiresAt > now + 60_000
  ) {
    return cachedTitleToken.token;
  }

  const data = await playfabRequest(
    titleId,
    "/Authentication/GetEntityToken",
    {},
    { "X-SecretKey": secretKey }
  );

  if (!data.EntityToken) {
    throw new Error("PlayFab Title EntityToken alınamadı.");
  }

  let expiresAt = now + 50 * 60 * 1000;
  if (data.TokenExpiration) {
    const parsed = Date.parse(data.TokenExpiration);
    if (!Number.isNaN(parsed)) expiresAt = parsed;
  }

  cachedTitleToken = {
    token: data.EntityToken,
    expiresAt,
    titleId,
  };

  return cachedTitleToken.token;
}

async function validateEntityToken(titleId, secretKey, playerToken) {
  if (!playerToken) throw new Error("X-EntityToken başlığı eksik.");

  const titleToken = await getTitleEntityToken(titleId, secretKey);

  const data = await playfabRequest(
    titleId,
    "/Authentication/ValidateEntityToken",
    { EntityToken: playerToken },
    { "X-EntityToken": titleToken }
  );

  const entityType = data?.Entity?.Type;
  const entityId = data?.Entity?.Id;
  const playFabId =
    data?.Lineage?.MasterPlayerAccountId ||
    (entityType === "master_player_account" ? entityId : null);

  if (!entityId || entityType !== "title_player_account") {
    throw new Error(
      `Geçersiz oyuncu EntityToken. Beklenen entity type: title_player_account; gelen: ${entityType || "bilinmiyor"}`
    );
  }

  if (!playFabId) {
    throw new Error("EntityToken içinden MasterPlayerAccountId çözümlenemedi.");
  }

  return { entityId, entityType, playFabId, titleToken };
}

function padLevel(level) {
  const n = Number.parseInt(level, 10);
  if (!Number.isInteger(n) || n < 1 || n > 12) {
    throw new Error("level 1 ile 12 arasında olmalıdır.");
  }
  return String(n).padStart(2, "0");
}

function resolveLeaderboardName(mode, level) {
  if (mode === "overall" || Number.parseInt(level, 10) === 0) {
    return "Overall_Time";
  }

  const nn = padLevel(level);
  if (mode === "time") return `Level_${nn}_Time`;
  if (mode === "score") return `Level_${nn}_Score`;

  throw new Error("Geçersiz mode. Kullanılabilir değerler: time, score, overall.");
}

function invalidateCache(name) {
  for (const key of leaderboardCache.keys()) {
    if (key.startsWith(`${name}:`)) leaderboardCache.delete(key);
  }
}

async function updateStandaloneLeaderboard(titleId, titleToken, name, entityId, value, metadata) {
  const current = await playfabRequest(
    titleId,
    "/Leaderboard/GetLeaderboardForEntities",
    {
      LeaderboardName: name,
      EntityIds: [entityId],
    },
    { "X-EntityToken": titleToken }
  );

  const currentEntry = (current.Rankings || []).find(
    (entry) => entry.Entity?.Id === entityId
  );
  const currentValue = currentEntry ? Number(currentEntry.Scores?.[0]) : null;

  if (Number.isFinite(currentValue) && currentValue > 0 && currentValue <= value) {
    return { updated: false, bestValue: currentValue };
  }

  await playfabRequest(
    titleId,
    "/Leaderboard/UpdateLeaderboardEntries",
    {
      LeaderboardName: name,
      Entries: [
        {
          EntityId: entityId,
          Scores: [String(value)],
          ...(metadata ? { Metadata: JSON.stringify(metadata) } : {}),
        },
      ],
    },
    { "X-EntityToken": titleToken }
  );

  invalidateCache(name);
  return { updated: true, bestValue: value };
}

// Progression Statistic (title_player_account) güncellemesi — Overall_Time için zorunludur.
// Eski /Server/UpdatePlayerStatistics Progression Statistic'i GÜNCELLEMEZ!
async function updateProgressionStatistic(titleId, titleToken, entityId, statName, value) {
  await playfabRequest(
    titleId,
    "/Statistic/UpdateStatistics",
    {
      Entity: {
        Id: entityId,
        Type: "title_player_account",
      },
      Statistics: [
        {
          Name: statName,
          Scores: [String(value)],
        },
      ],
    },
    { "X-EntityToken": titleToken }
  );

  invalidateCache(statName);
}

async function getProgressionLeaderboard(titleId, titleToken, name, limit) {
  const cacheKey = `${name}:${limit}`;
  const cached = leaderboardCache.get(cacheKey);

  if (cached && cached.expiresAt > Date.now()) return cached.data;
  if (cached) leaderboardCache.delete(cacheKey);

  const data = await playfabRequest(
    titleId,
    "/Leaderboard/GetLeaderboard",
    {
      LeaderboardName: name,
      PageSize: limit,
      StartingPosition: 1,
    },
    { "X-EntityToken": titleToken }
  );

  const rankings = data.Rankings || [];
  leaderboardCache.set(cacheKey, {
    data: rankings,
    expiresAt: Date.now() + LEADERBOARD_CACHE_TTL_MS,
  });

  return rankings;
}

function mapProgressionRows(rows, mode, localEntityId) {
  return rows.map((row, index) => {
    const entity = row.Entity || {};
    const value = Number(row.Scores?.[0] ?? 0);

    return {
      Rank: row.Rank ?? index + 1,
      DisplayName: row.DisplayName || "Oyuncu",
      Entity: entity,
      Scores: [String(value)],
      score: mode === "score" ? value : 0,
      timeMs: mode === "score" ? 0 : value,
      isLocalPlayer: entity.Id === localEntityId,
    };
  });
}

export default {
  async fetch(request, env) {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const titleId = (env.PLAYFAB_TITLE_ID || "").trim();
    const secretKey = (env.PLAYFAB_SECRET_KEY || "").trim();

    if (!titleId || !secretKey) {
      return jsonResponse(
        { ok: false, error: "PLAYFAB_TITLE_ID veya PLAYFAB_SECRET_KEY eksik." },
        500
      );
    }

    const url = new URL(request.url);
    const playerToken = request.headers.get("X-EntityToken");

    try {
      const identity = await validateEntityToken(titleId, secretKey, playerToken);

      // POST /submit?level=N
      if (request.method === "POST" && url.pathname === "/submit") {
        const level = Number.parseInt(url.searchParams.get("level") || "1", 10);
        const levelName = `Level_${padLevel(level)}_Time`;
        const body = await request.json();

        const timeMs = Math.round(Number(body.timeMs) || 0);
        const overallTimeMs = Math.round(Number(body.overallTimeMs) || 0);

        const updated = [];

        // Bölüm süreleri: standalone Progression Leaderboard.
        if (timeMs > 0 && timeMs < 3_600_000) {
          const result = await updateStandaloneLeaderboard(
            titleId,
            identity.titleToken,
            levelName,
            identity.entityId,
            timeMs,
            {
              suns: Number(body.suns) || 0,
              totalSuns: Number(body.totalSuns) || 0,
              deaths: Number(body.deaths) || 0,
            }
          );
          updated.push({
            name: levelName,
            bestTimeUpdated: result.updated,
            bestTimeMs: result.bestValue,
          });
        }

        // Overall_Time: PlayFab Progression Statistic (/Statistic/UpdateStatistics) -> Linked Leaderboard.
        if (overallTimeMs > 0 && overallTimeMs < 86_400_000) {
          await updateProgressionStatistic(
            titleId,
            identity.titleToken,
            identity.entityId,
            "Overall_Time",
            overallTimeMs
          );
          updated.push({
            name: "Overall_Time",
            overallTimeMs,
          });
        }

        if (!updated.length) {
          return jsonResponse(
            { ok: false, error: "Geçerli timeMs veya overallTimeMs değeri yok." },
            400
          );
        }

        return jsonResponse({
          ok: true,
          playFabId: identity.playFabId,
          entityId: identity.entityId,
          updated,
        });
      }

      // GET /leaderboard?level=N&mode=time|score|overall&limit=20
      if (request.method === "GET" && url.pathname === "/leaderboard") {
        const mode = (url.searchParams.get("mode") || "time").toLowerCase();
        const level = url.searchParams.get("level") || "1";
        const limit = Math.max(
          1,
          Math.min(100, Number.parseInt(url.searchParams.get("limit") || "20", 10))
        );

        const name = resolveLeaderboardName(mode, level);
        const rows = await getProgressionLeaderboard(
          titleId,
          identity.titleToken,
          name,
          limit
        );

        return jsonResponse({
          ok: true,
          mode,
          statistic: name,
          Rankings: mapProgressionRows(rows, mode, identity.entityId),
        });
      }

      return jsonResponse({ ok: false, error: "Not found" }, 404);
    } catch (error) {
      return jsonResponse(
        { ok: false, error: String(error?.message || error) },
        500
      );
    }
  },
};
