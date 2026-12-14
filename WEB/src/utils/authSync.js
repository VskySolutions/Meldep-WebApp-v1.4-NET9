
const CHANNEL_NAME = "meldep-auth-sync";
const STORAGE_KEY = "meldep-auth-sync-event";

let channel = null;

function getChannel() {
  if (typeof BroadcastChannel === "undefined") return null;

  if (!channel) {
    channel = new BroadcastChannel(CHANNEL_NAME);
  }

  return channel;
}

export function broadcastAuthEvent(type) {
  const message = {
    type,
    id: `${Date.now()}-${Math.random().toString(36).slice(2)}`
  };

  // Notify other tabs through BroadcastChannel.
  getChannel()?.postMessage(message);

  // Fallback for browsers without BroadcastChannel.
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(message));
  } catch (error) {
    console.error("[AUTH SYNC] Failed to broadcast storage event:", error);
  }
}

export function subscribeAuthEvents(callback) {
  const currentChannel = getChannel();
  const processedIds = new Set();

  const handleMessage = message => {
    if (!message?.id || processedIds.has(message.id)) return;

    processedIds.add(message.id);

    // Prevent the Set from growing indefinitely.
    if (processedIds.size > 100) {
      const oldestId = processedIds.values().next().value;
      processedIds.delete(oldestId);
    }
    callback(message);
  };

  const handleBroadcast = event => {
    handleMessage(event.data);
  };

  const handleStorage = event => {
    if (event.key !== STORAGE_KEY || !event.newValue) return;

    try {
      handleMessage(JSON.parse(event.newValue));
    } catch (error) {
      console.error("[AUTH SYNC] Invalid event:", error);
    }
  };

  currentChannel?.addEventListener("message", handleBroadcast);
  window.addEventListener("storage", handleStorage);

  return () => {
    currentChannel?.removeEventListener("message", handleBroadcast);
    window.removeEventListener("storage", handleStorage);
  };
}
