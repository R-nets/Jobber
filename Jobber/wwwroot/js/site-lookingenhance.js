// Password
function togglePassword(event, id) {
    const input = document.getElementById(id);
    const button = event.target;
    if (input) {
        if (input.type === "password") {
            input.type = "text";
            button.textContent = "Hide";
        } else {
            input.type = "password";
            button.textContent = "Show";
        }
    }
}

// Autofocus & Highlighting
window.addEventListener("DOMContentLoaded", () => {
    const firstInput = document.querySelector("form input:not([type=hidden])");
    if (firstInput) firstInput.focus();

    document.querySelectorAll("input, select").forEach(el => {
        el.addEventListener("focus", () => el.classList.add("input-focus"));
        el.addEventListener("blur", () => el.classList.remove("input-focus"));
    });

    // Role description
    const roleSelect = document.getElementById("role");
    const message = document.getElementById("role-message");

    if (roleSelect && message) {
        roleSelect.addEventListener("change", () => {
            const role = roleSelect.value;
            if (role === "Admin") {
                message.innerText = "Admins can manage users and system settings.";
            } else if (role === "HR") {
                message.innerText = "HRs can post jobs and manage applications.";
            } else {
                message.innerText = "Job Seekers can apply and view job listings.";
            }
        });
    }
});

// Toast notification
function showToast(msg) {
    const toast = document.getElementById("toast");
    if (toast) {
        toast.textContent = msg;
        toast.classList.add("show");
        setTimeout(() => toast.classList.remove("show"), 3000);
    }
}

// Confirm logout
function confirmLogout() {
    return confirm("Are you sure you want to logout?");
}