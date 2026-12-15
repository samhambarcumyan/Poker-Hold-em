export function api(path, method = "GET", body) {
    return request("/api/player" + path, method, body);
}

export async function request(path, method, body) {
    const options = { method, cache: "no-store", credentials: "same-origin" };
    if (body !== undefined) {
        options.headers = { "Content-Type": "application/json" };
        options.body = JSON.stringify(body);
    }
    let response;
    try {
        response = await fetch(path, options);
    } catch {
        throw new Error("Cannot reach the server. Please try again.");
    }
    if (!response.ok) {
        const detail = await response.text();
        const error = new Error((response.headers.get('content-type')?.startsWith('text/plain') && detail.length < 160 && detail) || `Request failed (HTTP ${response.status}).`);
        error.status = response.status;
        throw error;
    }
    if (response.status !== 204) return response.json();
}
