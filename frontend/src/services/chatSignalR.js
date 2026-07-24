import * as signalR from "@microsoft/signalr";
import { getAuthToken } from "@/api/apiClient"; // Путь к вашему файлу с getCurrentUser

let connection = null;

export function getConnection() {
  if (!connection) {
    connection = new signalR.HubConnectionBuilder()
      .withUrl("http://localhost:5282/chatHub", {
        // Передаем JWT токен для авторизации в SignalR:
        accessTokenFactory: () => getAuthToken()
      })
      .withAutomaticReconnect()
      .build();
  }
  return connection;
}

export async function startConnection() {
  const conn = getConnection();
  if (conn.state === "Connected") return conn;

  try {
    await conn.start();
    console.log("SignalR connected 🚀");
    return conn;
  } catch (err) {
    console.error("SignalR connection error:", err);
    await new Promise(resolve => setTimeout(resolve, 3000));
    return startConnection();
  }
}

export async function stopConnection() {
  if (connection && connection.state !== "Disconnected") {
    await connection.stop();
    connection = null;
    console.log("SignalR disconnected");
  }
}
