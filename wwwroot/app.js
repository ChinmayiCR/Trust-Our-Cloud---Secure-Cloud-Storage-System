const state = {
    token: localStorage.getItem("secure-cloud-token") || "",
    username: localStorage.getItem("secure-cloud-username") || "",
};

const registerForm = document.getElementById("register-form");
const loginForm = document.getElementById("login-form");
const uploadForm = document.getElementById("upload-form");
const shareForm = document.getElementById("share-form");
const replaceForm = document.getElementById("replace-form");
const filesList = document.getElementById("files-list");
const sessionLabel = document.getElementById("session-label");
const logoutButton = document.getElementById("logout-button");
const refreshButton = document.getElementById("refresh-button");
const statusBanner = document.getElementById("status-banner");

function setSession(token, username) {
    state.token = token;
    state.username = username;

    if (token) {
        localStorage.setItem("secure-cloud-token", token);
        localStorage.setItem("secure-cloud-username", username);
    } else {
        localStorage.removeItem("secure-cloud-token");
        localStorage.removeItem("secure-cloud-username");
    }

    sessionLabel.textContent = token
        ? `Logged in as ${username}`
        : "Not logged in";
}

function showStatus(message, isError = false) {
    statusBanner.textContent = message;
    statusBanner.hidden = false;
    statusBanner.classList.toggle("error", isError);
    window.clearTimeout(showStatus.timeoutId);
    showStatus.timeoutId = window.setTimeout(() => {
        statusBanner.hidden = true;
    }, 3500);
}

async function apiFetch(url, options = {}) {
    const headers = new Headers(options.headers || {});
    if (state.token) {
        headers.set("Authorization", `Bearer ${state.token}`);
    }

    const response = await fetch(url, { ...options, headers });
    if (!response.ok) {
        let message = "Request failed.";
        try {
            const payload = await response.json();
            if (payload.message) {
                message = payload.message;
            }
        } catch {
            message = response.statusText || message;
        }
        throw new Error(message);
    }

    return response;
}

function renderFiles(files) {
    if (!files.length) {
        filesList.className = "files-list empty-state";
        filesList.textContent = "No files yet. Upload something secure.";
        return;
    }

    filesList.className = "files-list";
    filesList.innerHTML = files.map((file) => `
        <article class="file-item">
            <div>
                <h4>${file.fileName}</h4>
                <div class="file-meta">
                    <span>ID: ${file.id}</span>
                    <span>Owner: ${file.ownerUsername}</span>
                    <span>Size: ${file.sizeInBytes} bytes</span>
                    <span>Type: ${file.contentType}</span>
                    <span>Permission: ${file.canEdit ? "Edit" : "Read"}</span>
                </div>
            </div>
            <div>
                <button type="button" data-download="${file.id}">Download</button>
            </div>
        </article>
    `).join("");

    for (const button of filesList.querySelectorAll("[data-download]")) {
        button.addEventListener("click", async () => {
            try {
                const fileId = button.getAttribute("data-download");
                const response = await apiFetch(`/api/files/${fileId}/download`);
                const blob = await response.blob();
                const disposition = response.headers.get("Content-Disposition") || "";
                const match = disposition.match(/filename="?([^"]+)"?/i);
                const fileName = match ? match[1] : "downloaded-file";
                const url = URL.createObjectURL(blob);
                const anchor = document.createElement("a");
                anchor.href = url;
                anchor.download = fileName;
                anchor.click();
                URL.revokeObjectURL(url);
            } catch (error) {
                showStatus(error.message, true);
            }
        });
    }
}

async function refreshFiles() {
    if (!state.token) {
        renderFiles([]);
        filesList.className = "files-list empty-state";
        filesList.textContent = "Log in to view your files.";
        return;
    }

    const response = await apiFetch("/api/files");
    const files = await response.json();
    renderFiles(files);
}

registerForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const formData = new FormData(registerForm);
    try {
        const response = await apiFetch("/api/auth/register", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                username: formData.get("username"),
                password: formData.get("password"),
            }),
        });

        const payload = await response.json();
        setSession(payload.token, payload.username);
        registerForm.reset();
        showStatus("Account created and signed in.");
        await refreshFiles();
    } catch (error) {
        showStatus(error.message, true);
    }
});

loginForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const formData = new FormData(loginForm);
    try {
        const response = await apiFetch("/api/auth/login", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                username: formData.get("username"),
                password: formData.get("password"),
            }),
        });

        const payload = await response.json();
        setSession(payload.token, payload.username);
        loginForm.reset();
        showStatus("Logged in successfully.");
        await refreshFiles();
    } catch (error) {
        showStatus(error.message, true);
    }
});

uploadForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const formData = new FormData(uploadForm);

    try {
        await apiFetch("/api/files/upload", {
            method: "POST",
            body: formData,
        });

        uploadForm.reset();
        showStatus("File encrypted and uploaded.");
        await refreshFiles();
    } catch (error) {
        showStatus(error.message, true);
    }
});

shareForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const formData = new FormData(shareForm);
    const fileId = formData.get("fileId");

    try {
        await apiFetch(`/api/files/${fileId}/share`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                username: formData.get("username"),
                canEdit: Boolean(formData.get("canEdit")),
            }),
        });

        shareForm.reset();
        showStatus("File shared.");
        await refreshFiles();
    } catch (error) {
        showStatus(error.message, true);
    }
});

replaceForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const formData = new FormData(replaceForm);
    const fileId = formData.get("fileId");

    try {
        await apiFetch(`/api/files/${fileId}/replace`, {
            method: "POST",
            body: formData,
        });

        replaceForm.reset();
        showStatus("File content replaced.");
        await refreshFiles();
    } catch (error) {
        showStatus(error.message, true);
    }
});

logoutButton.addEventListener("click", () => {
    setSession("", "");
    renderFiles([]);
    filesList.className = "files-list empty-state";
    filesList.textContent = "Log in to view your files.";
    showStatus("Logged out.");
});

refreshButton.addEventListener("click", async () => {
    try {
        await refreshFiles();
        showStatus("File list refreshed.");
    } catch (error) {
        showStatus(error.message, true);
    }
});

setSession(state.token, state.username);
refreshFiles().catch((error) => showStatus(error.message, true));
