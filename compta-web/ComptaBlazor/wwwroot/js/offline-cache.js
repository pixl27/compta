// Offline Cache Manager
// Stocke les données localement et gère une queue de synchronisation

const OfflineCache = {
    // Clés de stockage
    KEYS: {
        ECRITURES: 'compta_ecritures_cache',
        COMPTES: 'compta_comptes_cache',
        JOURNAUX: 'compta_journaux_cache',
        SYNC_QUEUE: 'compta_sync_queue',
        IS_OFFLINE: 'compta_is_offline'
    },

    // Sauvegarder des données en cache
    save: function (key, data) {
        try {
            localStorage.setItem(key, JSON.stringify(data));
            return true;
        } catch (e) {
            console.error('OfflineCache.save error:', e);
            return false;
        }
    },

    // Charger des données du cache
    load: function (key) {
        try {
            const data = localStorage.getItem(key);
            return data ? JSON.parse(data) : null;
        } catch (e) {
            console.error('OfflineCache.load error:', e);
            return null;
        }
    },

    // Supprimer du cache
    remove: function (key) {
        localStorage.removeItem(key);
    },

    // Ajouter une action à la queue de synchronisation
    queueAction: function (action) {
        const queue = this.load(this.KEYS.SYNC_QUEUE) || [];
        queue.push({
            id: Date.now().toString(36) + Math.random().toString(36).substr(2),
            action: action.action,      // 'save_ecriture', 'delete_ecriture', etc.
            data: action.data,
            timestamp: new Date().toISOString()
        });
        this.save(this.KEYS.SYNC_QUEUE, queue);
        console.log('Action queued for sync:', action.action);
        return true;
    },

    // Obtenir la queue de synchronisation
    getQueue: function () {
        return this.load(this.KEYS.SYNC_QUEUE) || [];
    },

    // Vider la queue après synchronisation
    clearQueue: function () {
        this.save(this.KEYS.SYNC_QUEUE, []);
    },

    // Supprimer une action de la queue
    removeFromQueue: function (actionId) {
        const queue = this.getQueue();
        const filtered = queue.filter(a => a.id !== actionId);
        this.save(this.KEYS.SYNC_QUEUE, filtered);
    },

    // Compter les actions en attente
    getPendingCount: function () {
        return this.getQueue().length;
    },

    // Définir le mode offline
    setOfflineMode: function (isOffline) {
        this.save(this.KEYS.IS_OFFLINE, isOffline);
    },

    // Vérifier si en mode offline
    isOffline: function () {
        return this.load(this.KEYS.IS_OFFLINE) === true;
    },

    // Cache les écritures par journal
    cacheEcritures: function (journalCode, ecritures) {
        const allCache = this.load(this.KEYS.ECRITURES) || {};
        allCache[journalCode] = ecritures;
        this.save(this.KEYS.ECRITURES, allCache);
    },

    // Récupérer les écritures cachées
    getCachedEcritures: function (journalCode) {
        const allCache = this.load(this.KEYS.ECRITURES) || {};
        return allCache[journalCode] || [];
    },

    // Cache les comptes
    cacheComptes: function (comptes) {
        this.save(this.KEYS.COMPTES, comptes);
    },

    // Récupérer les comptes cachés
    getCachedComptes: function () {
        return this.load(this.KEYS.COMPTES) || [];
    },

    // Cache les journaux
    cacheJournaux: function (journaux) {
        this.save(this.KEYS.JOURNAUX, journaux);
    },

    // Récupérer les journaux cachés
    getCachedJournaux: function () {
        return this.load(this.KEYS.JOURNAUX) || [];
    },

    // Vider tout le cache
    clearAll: function () {
        Object.values(this.KEYS).forEach(key => this.remove(key));
        console.log('Cache cleared');
    }
};

// Détection de connexion réseau
window.addEventListener('online', function () {
    console.log('Network: Online');
    OfflineCache.setOfflineMode(false);
    // Notifier Blazor
    if (window.DotNetOfflineHelper) {
        window.DotNetOfflineHelper.invokeMethodAsync('OnConnectionRestored');
    }
});

window.addEventListener('offline', function () {
    console.log('Network: Offline');
    OfflineCache.setOfflineMode(true);
    // Notifier Blazor
    if (window.DotNetOfflineHelper) {
        window.DotNetOfflineHelper.invokeMethodAsync('OnConnectionLost');
    }
});

// Fonctions exposées à Blazor
window.offlineCache = {
    save: (key, data) => OfflineCache.save(key, JSON.parse(data)),
    load: (key) => JSON.stringify(OfflineCache.load(key)),
    queueAction: (actionJson) => OfflineCache.queueAction(JSON.parse(actionJson)),
    getQueue: () => JSON.stringify(OfflineCache.getQueue()),
    clearQueue: () => OfflineCache.clearQueue(),
    getPendingCount: () => OfflineCache.getPendingCount(),
    isOffline: () => !navigator.onLine,
    setDotNetHelper: (helper) => { window.DotNetOfflineHelper = helper; },
    cacheEcritures: (journalCode, ecrituresJson) => OfflineCache.cacheEcritures(journalCode, JSON.parse(ecrituresJson)),
    getCachedEcritures: (journalCode) => JSON.stringify(OfflineCache.getCachedEcritures(journalCode)),
    cacheComptes: (comptesJson) => OfflineCache.cacheComptes(JSON.parse(comptesJson)),
    getCachedComptes: () => JSON.stringify(OfflineCache.getCachedComptes()),
    cacheJournaux: (journauxJson) => OfflineCache.cacheJournaux(JSON.parse(journauxJson)),
    getCachedJournaux: () => JSON.stringify(OfflineCache.getCachedJournaux())
};

console.log('OfflineCache loaded. Online:', navigator.onLine);
