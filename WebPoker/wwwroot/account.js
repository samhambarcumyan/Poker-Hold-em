import { setupDeposits } from "./deposit.js";
import { api } from "./api.js";

const account = document.querySelector("#account");
const loading = document.querySelector("#loading");
const message = document.querySelector("#message");
let player;
setupDeposits(async () => showPlayer(await api("/me")));

function showPlayer(profile) {
    player = profile;
    document.querySelector("#add-chips").hidden = !profile.depositsEnabled;
    document.querySelector("#player-name").textContent = profile.nickname;
    document.querySelector("#balance").textContent = profile.balance.toLocaleString("en-US", {minimumFractionDigits: 2, maximumFractionDigits: 2});
    document.querySelector("#player-id").textContent = profile.id;
    document.querySelector("#points").textContent = BigInt(profile.points).toLocaleString("en-US");
    document.querySelector("#rating").textContent = profile.rating;
    document.querySelector("#wins").textContent = profile.wins;
    const status = document.querySelector("#account-status");
    status.dataset.state = profile.accountStatus;
    status.textContent = ({ Active: "Active", IsRisked: "At risk", Blocked: "Blocked" })[profile.accountStatus] ?? "Unknown status";
}

window.addEventListener("pagehide", () => {
    account.hidden = true;
    loading.hidden = false;
});

window.addEventListener("pageshow", async () => {
    try {
        showPlayer(await api("/me"));
        loading.hidden = true;
        account.hidden = false;
    } catch (error) {
        if (error.status === 401) location.replace("/?mode=login");
        else loading.textContent = error.message;
    }
});

function showError(error) {
    if (error.status === 401) location.replace("/?mode=login");
    else message.textContent = error.message;
}

function onSubmit(id, action) {
    const form = document.getElementById(id);
    form.addEventListener("submit", async event => {
        event.preventDefault();
        const button = form.querySelector("button");
        if (button.disabled) return;
        button.disabled = true;
        message.textContent = "";
        try {
            await action(Object.fromEntries(new FormData(form)));
            form.reset();
        } catch (error) {
            showError(error);
        } finally {
            button.disabled = false;
        }
    });
}

onSubmit("nickname-form", async fields => {
    await api(`/${player.id}/nickname`, "PATCH", fields);
    showPlayer(await api("/me"));
    message.textContent = "Nickname updated.";
});

onSubmit("password-form", async fields => {
    await api(`/${player.id}/password`, "PATCH", fields);
    message.textContent = "Password updated.";
});

onSubmit("delete-form", async () => {
    await api(`/${player.id}`, "DELETE");
    location.replace("/");
});

document.querySelector("#logout").addEventListener("click", async () => {
    try {
        await api("/logout", "POST");
        location.replace("/?mode=login");
    } catch (error) {
        showError(error);
    }
});
