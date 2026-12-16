// ==========================================
// CONFIGURATION
// ==========================================

const API_BASE_URL = "";

const API = {
    prices: "/api/prices",
    orders: "/api/orders",
    trades: "/api/trades",
    positions: "/api/positions",
    health: "/api/health"
};

let connection = null;

let marketPrices = {};
let selectedSymbol = "BTC-USD";


// ==========================================
// COMMON API HELPER
// ==========================================

async function apiRequest(url, options = {}) {

    const response = await fetch(API_BASE_URL + url, {
        ...options,
        headers: {
            "Content-Type": "application/json",
            ...(options.headers || {})
        }
    });

    const text = await response.text();

    let data = null;

    try {
        data = text ? JSON.parse(text) : null;
    } catch {
        data = text;
    }

    if (!response.ok) {

        const message =
            typeof data === "string"
                ? data
                : data?.message || data?.title || "API request failed";

        throw new Error(message);
    }

    return data;
}


// ==========================================
// HELPER FUNCTIONS
// ==========================================

function getValue(obj, ...keys) {

    if (!obj) return undefined;

    for (const key of keys) {

        const foundKey = Object.keys(obj)
            .find(k => k.toLowerCase() === key.toLowerCase());

        if (foundKey !== undefined) {
            return obj[foundKey];
        }
    }

    return undefined;
}

function formatNumber(value, decimals = 5) {

    const number = Number(value);

    if (!Number.isFinite(number)) return "0";

    return number.toFixed(decimals);
}

function formatDate(value) {

    if (!value) return "--";

    const date = new Date(value);

    if (isNaN(date.getTime())) return value;

    return date.toLocaleString();
}

function showMessage(message, success = false) {

    const element = document.getElementById("orderMessage");

    element.textContent = message;

    element.className = success
        ? "order-message text-success"
        : "order-message text-danger";
}


// ==========================================
// CONNECTION STATUS
// ==========================================

function updateConnectionStatus(status) {

    const element = document.getElementById("connectionStatus");
    const connectionText = document.getElementById("connectionText");

    element.textContent = status;
    connectionText.textContent = status;

    element.className = "status";

    if (status === "Connected") {
        element.classList.add("connected");
    }
    else if (status === "Connecting") {
        element.classList.add("connecting");
    }
    else {
        element.classList.add("disconnected");
    }
}


// ==========================================
// LOAD MARKET PRICES
// ==========================================

async function loadPrices() {

    try {

        const response = await apiRequest(API.prices);

        const prices = Array.isArray(response)
            ? response
            : response?.data || response?.items || [];

        prices.forEach(price => updatePrice(price));

        renderPriceTable();

    }
    catch (error) {

        console.error("Price API Error:", error);

    }
}


// ==========================================
// UPDATE PRICE
// ==========================================

function updatePrice(price) {

    if (!price) return;

    const symbol = getValue(
        price,
        "symbol",
        "instrument",
        "ticker"
    );

    if (!symbol) return;

    const bid = Number(getValue(price, "bid", "bidPrice"));
    const ask = Number(getValue(price, "ask", "askPrice"));

    if (!Number.isFinite(bid) || !Number.isFinite(ask)) {
        return;
    }

    marketPrices[symbol] = {
        symbol,
        bid,
        ask,
        timestamp: getValue(price, "timestamp", "lastUpdated", "time")
    };

    renderPriceTable();

    updateSelectedPrice();

    document.getElementById("marketCount").textContent =
        Object.keys(marketPrices).length;
}


// ==========================================
// RENDER PRICE TABLE
// ==========================================

function renderPriceTable() {

    const table = document.getElementById("priceTable");

    const prices = Object.values(marketPrices);

    if (prices.length === 0) {

        table.innerHTML = `
            <tr>
                <td colspan="5" class="empty-message">
                    Waiting for market prices...
                </td>
            </tr>
        `;

        return;
    }

    table.innerHTML = "";

    prices.forEach(price => {

        const spread = price.ask - price.bid;

        const row = document.createElement("tr");

        const values = [
            price.symbol,
            formatNumber(price.bid),
            formatNumber(price.ask),
            formatNumber(spread),
            formatDate(price.timestamp)
        ];

        values.forEach(value => {

            const cell = document.createElement("td");

            cell.textContent = value;

            row.appendChild(cell);

        });

        table.appendChild(row);

    });
}


// ==========================================
// SELECTED INSTRUMENT PRICE
// ==========================================

function updateSelectedPrice() {

    const symbol = document.getElementById("symbol").value;

    const price = marketPrices[symbol];

    document.getElementById("pnlSymbol").textContent = symbol;

    if (!price) {

        document.getElementById("currentPrice").textContent = "--";

        return;
    }

    document.getElementById("currentPrice").textContent =
        `${formatNumber(price.bid)} / ${formatNumber(price.ask)}`;
}


// ==========================================
// PLACE BUY / SELL ORDER
// ==========================================

async function placeOrder(side) {

    const symbol = document.getElementById("symbol").value;

    const quantity = Number(
        document.getElementById("quantity").value
    );

    if (!Number.isFinite(quantity) || quantity <= 0) {

        showMessage("Please enter a valid quantity.");

        return;
    }

    if (!marketPrices[symbol]) {

        showMessage("Market price is not available.");

        return;
    }

    const order = {
        symbol: symbol,
        side: side,
        quantity: quantity,
        orderType: "Market"
    };

    try {

        showMessage("Submitting order...", true);

        const result = await apiRequest(API.orders, {
            method: "POST",
            body: JSON.stringify(order)
        });

        showMessage(
            `${side} order executed successfully!`,
            true
        );

        document.getElementById("quantity").value = "";

        console.log("Order Response:", result);

        await loadTrades();

        await loadPositions();

    }
    catch (error) {

        console.error("Order Error:", error);

        showMessage(error.message);

    }
}


// ==========================================
// LOAD TRADE HISTORY
// ==========================================

async function loadTrades() {

    try {

        const response = await apiRequest(API.trades);

        const trades = Array.isArray(response)
            ? response
            : response?.data || response?.items || [];

        renderTrades(trades);

    }
    catch (error) {

        console.error("Trade API Error:", error);

    }
}


// ==========================================
// RENDER TRADE HISTORY
// ==========================================

function renderTrades(trades) {

    const table = document.getElementById("tradeTable");

    document.getElementById("totalTrades").textContent = trades.length;

    document.getElementById("tradeCount").textContent = trades.length;

    if (trades.length === 0) {

        table.innerHTML = `
            <tr>
                <td colspan="7" class="empty-message">
                    No trades available.
                </td>
            </tr>
        `;

        return;
    }

    table.innerHTML = "";

    trades.forEach(trade => {

        const row = document.createElement("tr");

        const values = [
            getValue(trade, "id", "tradeId"),
            getValue(trade, "symbol"),
            getValue(trade, "side"),
            getValue(trade, "quantity"),
            formatNumber(getValue(trade, "price"), 5),
            formatDate(getValue(trade, "timestamp")),
            getValue(trade, "status")
        ];

        values.forEach(value => {

            const cell = document.createElement("td");

            cell.textContent = value ?? "--";

            row.appendChild(cell);

        });

        table.appendChild(row);

    });
}


// ==========================================
// LOAD POSITIONS
// ==========================================

async function loadPositions() {

    try {

        const response = await apiRequest(API.positions);

        const positions = Array.isArray(response)
            ? response
            : response?.data || response?.items || [response];

        renderPositions(positions);

    }
    catch (error) {

        console.error("Position API Error:", error);

    }
}


// ==========================================
// RENDER POSITIONS
// ==========================================

function renderPositions(positions) {

    let buy = 0;
    let sell = 0;
    let net = 0;
    let open = 0;
    let totalPnL = 0;

    positions.forEach(position => {

        if (!position) return;

        buy += Number(getValue(
            position,
            "buyQuantity",
            "totalBuyQuantity"
        )) || 0;

        sell += Number(getValue(
            position,
            "sellQuantity",
            "totalSellQuantity"
        )) || 0;

        net += Number(getValue(
            position,
            "netPosition"
        )) || 0;

        totalPnL += Number(getValue(
            position,
            "totalPnL",
            "pnl"
        )) || 0;

        if (Number(getValue(position, "netPosition")) !== 0) {
            open++;
        }

    });

    document.getElementById("openPositions").textContent = open;

    document.getElementById("buyPositions").textContent =
        formatNumber(buy, 2);

    document.getElementById("sellPositions").textContent =
        formatNumber(sell, 2);

    document.getElementById("netPosition").textContent =
        formatNumber(net, 2);

    document.getElementById("totalPnL").textContent =
        formatNumber(totalPnL);

}


// ==========================================
// PROFIT AND LOSS
// ==========================================

async function loadPnL() {

    try {

        const response = await apiRequest(API.positions);

        const positions = Array.isArray(response)
            ? response
            : response?.data || response?.items || [response];

        let unrealized = 0;
        let realized = 0;

        positions.forEach(position => {

            if (!position) return;

            unrealized += Number(getValue(
                position,
                "unrealizedPnL"
            )) || 0;

            realized += Number(getValue(
                position,
                "realizedPnL"
            )) || 0;

        });

        document.getElementById("realizedPnL").textContent =
            formatNumber(realized);

        document.getElementById("unrealizedPnL").textContent =
            formatNumber(unrealized);

        const total = unrealized + realized;

        document.getElementById("totalPnL").textContent =
            formatNumber(total);

    }
    catch (error) {

        console.error("P&L Error:", error);

    }
}


// ==========================================
// SIGNALR CONNECTION
// ==========================================

async function startSignalR() {

    if (!window.signalR) {

        console.error("SignalR library not loaded.");

        updateConnectionStatus("Error");

        return;
    }

    connection = new signalR.HubConnectionBuilder()
        .withUrl("/priceHub")
        .withAutomaticReconnect()
        .build();


    // Receive price events

    const priceEvents = [
        "ReceivePrice",
        "PriceUpdated",
        "UpdatePrice",
        "ReceivePriceUpdate"
    ];

    priceEvents.forEach(eventName => {

        connection.on(eventName, price => {

            console.log("SignalR Price:", price);

            updatePrice(price);

        });

    });


    connection.onreconnecting(() => {

        updateConnectionStatus("Connecting");

    });


    connection.onreconnected(() => {

        updateConnectionStatus("Connected");

        loadPrices();

    });


    connection.onclose(() => {

        updateConnectionStatus("Disconnected");

    });


    try {

        updateConnectionStatus("Connecting");

        await connection.start();

        updateConnectionStatus("Connected");

        console.log("SignalR Connected Successfully.");

    }
    catch (error) {

        console.error("SignalR Connection Error:", error);

        updateConnectionStatus("Disconnected");

        setTimeout(startSignalR, 5000);

    }
}


// ==========================================
// HEALTH CHECK
// ==========================================

async function checkHealth() {

    try {

        await apiRequest(API.health);

        console.log("API Health: Running");

    }
    catch (error) {

        console.error("API Health Error:", error);

    }
}


// ==========================================
// INITIALIZE DASHBOARD
// ==========================================

async function initializeDashboard() {

    console.log("Initializing Trading Dashboard...");

    document.getElementById("symbol")
        .addEventListener("change", updateSelectedPrice);

    await checkHealth();

    await loadPrices();

    await loadTrades();

    await loadPositions();

    await loadPnL();

    await startSignalR();

    // Refresh REST data periodically as a fallback.

    setInterval(loadPrices, 10000);

    setInterval(loadTrades, 15000);

    setInterval(loadPositions, 15000);

    setInterval(loadPnL, 15000);

}


// ==========================================
// START APPLICATION
// ==========================================

document.addEventListener(
    "DOMContentLoaded",
    initializeDashboard
);