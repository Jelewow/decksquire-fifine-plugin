(() => {
    const form = document.getElementById("device-form");
    const save = document.getElementById("save");
    const refresh = document.getElementById("refresh");
    const status = document.getElementById("status");
    const outputAction = "local.fifine.micmute.output";
    let socket;
    let action;
    let context;
    let fields = [];
    let settings = {};
    let devices = [];
    let defaults = {};

    function send(event, payload) {
        if (!socket || socket.readyState !== WebSocket.OPEN) return false;
        const message = { event, context, payload };
        if (event === "sendToPlugin") message.action = action;
        socket.send(JSON.stringify(message));
        return true;
    }

    function loadDevices() {
        if (send("sendToPlugin", { request: "devices" })) status.textContent = "Загружаем устройства…";
    }

    function updateSave() {
        const values = fields.map(field => field.value);
        save.disabled = values.some(value => !value) ||
            (action === outputAction && values[0] === values[1]);
    }

    function option(field, id, label, name = label) {
        const item = new Option(label, id);
        item.dataset.deviceName = name;
        field.add(item);
    }

    function render() {
        const audio = action === outputAction;
        const names = new Map();
        for (const device of devices) names.set(device.name, (names.get(device.name) || 0) + 1);
        for (const field of fields) {
            const value = settings[field.id] || defaults[field.id] || (audio ? "" : "auto");
            field.options.length = 0;
            if (audio) option(field, "", "Выберите выход");
            else option(field, "auto", "Автоматически");
            for (const device of devices) {
                const label = names.get(device.name) > 1
                    ? device.name + " (" + device.id.slice(-9).replace(/[{}]/g, "") + ")"
                    : device.name;
                option(field, device.id, label, device.name);
            }
            if (value && value !== "auto" && !devices.some(device => device.id === value)) {
                const name = settings[field.id + "Name"] || "Сохранённое устройство";
                option(field, value, name + " (недоступно)", name);
            }
            field.value = value;
            field.disabled = false;
        }
        status.textContent = audio && devices.length < 2
            ? "Выберите два подключённых выхода Windows."
            : "";
        updateSave();
    }

    form.addEventListener("change", updateSave);
    form.addEventListener("submit", event => {
        event.preventDefault();
        updateSave();
        if (save.disabled) return;
        const next = Object.assign({}, settings);
        for (const field of fields) {
            next[field.id] = field.value;
            next[field.id + "Name"] = field.selectedOptions[0].dataset.deviceName;
        }
        if (send("setSettings", next)) {
            settings = next;
            status.textContent = "Сохранено.";
        }
    });
    refresh.addEventListener("click", loadDevices);

    window.connectElgatoStreamDeckSocket = (port, uuid, registerEvent, info, actionInfo) => {
        if (socket) return;
        const definition = typeof actionInfo === "string" ? JSON.parse(actionInfo) : actionInfo;
        action = definition.action;
        context = uuid;
        settings = (definition.payload && definition.payload.settings) || {};
        const group = document.getElementById(action === outputAction ? "audio" : "battery");
        group.hidden = false;
        fields = Array.from(group.querySelectorAll("select"));

        socket = new WebSocket("ws://127.0.0.1:" + port);
        socket.onopen = () => {
            socket.send(JSON.stringify({ event: registerEvent, uuid }));
            refresh.disabled = false;
            loadDevices();
        };
        socket.onmessage = event => {
            const message = JSON.parse(event.data);
            const payload = message.payload || {};
            if (message.event === "sendToPropertyInspector" && Array.isArray(payload.devices)) {
                devices = payload.devices;
                defaults = payload.defaults || {};
                render();
            }
            if (message.event === "didReceiveSettings" && payload.settings) {
                settings = payload.settings;
                render();
            }
        };
        socket.onclose = () => {
            refresh.disabled = save.disabled = true;
            status.textContent = "Связь с Control Deck закрыта.";
        };
    };

    if (Array.isArray(window.argv) && window.argv.length >= 5) {
        window.connectElgatoStreamDeckSocket(...window.argv);
    }
})();
