import { request } from "./api.js";

export function setupDeposits(refreshPlayer) {
    const byId = id => document.getElementById(id);
    const dialog = byId("wallet");
    const deposit = byId("deposit-form");
    const confirm = byId("confirm-form");
    const success = byId("deposit-success");
    const title = byId("wallet-title");
    const error = byId("wallet-error");
    const amount = deposit.elements.amount;
    const presets = deposit.querySelectorAll("[data-chips]");
    const format = value => value.toLocaleString("en-US");
    let pending, timer, busy = false, generation = 0;

    function updateAmount() {
        const chips = amount.valueAsNumber;
        for (const option of presets)
            option.setAttribute("aria-pressed", Number(option.dataset.chips) === chips);
        byId("wallet-total").textContent = amount.validity.valid ? format(chips) + " AMD" : "—";
    }

    function tick() {
        const seconds = Math.max(0, Math.ceil((pending.deadline - Date.now()) / 1000));
        byId("expiry").textContent = Math.floor(seconds / 60) + ":" + String(seconds % 60).padStart(2, "0");
        if (!seconds) {
            clearInterval(timer);
            error.textContent = "Code expired. Start over to request a new code.";
            confirm.elements.code.value = "";
            confirm.querySelector("[type=submit]").disabled = true;
        }
    }

    function show(step, heading) {
        clearInterval(timer);
        title.textContent = heading;
        error.textContent = "";
        for (const section of [deposit, confirm, success]) section.hidden = section !== step;
        byId("wallet-balance").textContent = byId("balance").textContent + " chips";
        byId("payment-id").textContent = pending?.transactionId ?? "";
        dialog.scrollTop = 0;
    }

    function start() {
        pending = null;
        deposit.reset();
        confirm.reset();
        show(deposit, "Add chips");
        updateAmount();
        if (!dialog.open) dialog.showModal();
        amount.focus();
    }

    function lock(value) {
        busy = value;
        for (const control of dialog.querySelectorAll("input, button")) control.disabled = value;
        dialog.setAttribute("aria-busy", value);
    }

    async function submit(event) {
        event.preventDefault();
        const form = event.currentTarget;
        if (busy || form.hidden) return;
        const confirming = form === confirm;
        if (confirming && Date.now() >= pending.deadline) return tick();
        const version = generation;
        const data = confirming
            ? { transactionId: pending.transactionId, code: confirm.elements.code.value }
            : { bankCardId: deposit.elements.bankCardId.valueAsNumber, amount: amount.valueAsNumber, cvv: deposit.elements.cvv.value };
        deposit.elements.cvv.value = "";
        confirm.elements.code.value = "";
        error.textContent = "";
        lock(true);
        const button = form.querySelector("[type=submit]");
        const label = button.textContent;
        button.textContent = confirming ? "Confirming…" : "Creating deposit…";
        try {
            const result = await request(confirming ? "/api/payment/confirm" : "/api/payment/deposit", "POST", data);
            if (version !== generation) return;
            if (!confirming) {
                const deadline = Date.parse(result.codeExpiresAt);
                if (!result.transactionId || !Number.isFinite(deadline)) throw new Error("Invalid deposit response.");
                pending = { transactionId: result.transactionId, deadline };
                show(confirm, "Confirm deposit");
                byId("payment-summary").textContent = format(data.amount) + " chips · " + format(data.amount) + " AMD · Test card #" + data.bankCardId;
                timer = setInterval(tick, 1000);
            } else {
                pending = null;
                show(success, "Deposit complete");
                byId("chips-added").textContent = "+" + format(result.chips) + " chips";
                byId("wallet-result").textContent = "Refreshing your balance…";
                title.focus();
                try {
                    await refreshPlayer();
                    byId("wallet-balance").textContent = byId("balance").textContent + " chips";
                    byId("wallet-result").textContent = "Your chips are ready to play.";
                } catch {
                    byId("wallet-result").textContent = "Deposit confirmed. Reload your account to see the new balance.";
                }
            }
        } catch (e) {
            if (version !== generation) return;
            if (e.status === 401) return location.replace("/?mode=login");
            if (confirming && (!e.status || e.status >= 500)) {
                pending = null;
                show(success, "Check your balance");
                byId("chips-added").textContent = "";
                byId("wallet-result").textContent = "Confirmation was interrupted. Reload your account and check the balance before trying again.";
            } else {
                error.textContent = e.status === 404 ? "The practice bank is unavailable." : e.message;
            }
        } finally {
            button.textContent = label;
            if (version === generation) {
                lock(false);
                if (pending) {
                    tick();
                    confirm.elements.code.focus();
                }
            }
        }
    }

    for (const option of presets) option.onclick = () => {
        amount.value = option.dataset.chips;
        updateAmount();
    };
    amount.oninput = updateAmount;
    byId("add-chips").onclick = start;
    byId("restart-payment").onclick = start;
    byId("wallet-close").onclick = byId("wallet-done").onclick = () => dialog.close();
    deposit.onsubmit = confirm.onsubmit = submit;
    dialog.oncancel = event => { if (busy) event.preventDefault(); };
    function reset() {
        generation++;
        clearInterval(timer);
        pending = null;
        deposit.reset();
        confirm.reset();
        lock(false);
    }
    dialog.onclose = reset;
    window.addEventListener("pagehide", () => { reset(); dialog.close(); });
}
