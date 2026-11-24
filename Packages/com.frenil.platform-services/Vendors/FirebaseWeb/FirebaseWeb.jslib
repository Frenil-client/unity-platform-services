// Firebase JS SDK(compat) 브리지. FirebaseWebBridge.cs 가 부른다.
// 비동기 호출은 (요청 번호, 결과 JSON) 으로 C# 콜백을 부른다. 결과는 {"ok":true,...} 또는 {"ok":false,"code":"...","message":"..."}.
// SDK 스크립트는 처음 Init 때 gstatic CDN 에서 차례로 불러온다(WebGL 템플릿을 바꾸지 않는다).
var PSFirebaseWeb = {
    $PSFW: {
        callback: null,
        app: null,
        analytics: null,
        collection: false,

        reply: function (id, value) {
            var json = JSON.stringify(value);
            var size = lengthBytesUTF8(json) + 1;
            var buffer = _malloc(size);
            stringToUTF8(json, buffer, size);
            {{{ makeDynCall('vii', 'PSFW.callback') }}}(id, buffer);
            _free(buffer);
        },

        fail: function (id, error) {
            PSFW.reply(id, {
                ok: false,
                code: (error && error.code) ? String(error.code) : 'FIREBASE_WEB',
                message: (error && error.message) ? String(error.message) : String(error)
            });
        },

        load: function (urls, done, failed) {
            if (urls.length === 0) { done(); return; }
            var script = document.createElement('script');
            script.src = urls[0];
            script.onload = function () { PSFW.load(urls.slice(1), done, failed); };
            script.onerror = function () { failed({ code: 'FIREBASE_WEB_LOAD', message: 'Failed to load ' + urls[0] }); };
            document.head.appendChild(script);
        },

        // 저장된 로그인 복원이 끝난 뒤의 사용자. 복원 전에 currentUser 를 보면 늘 null 이다.
        restoredUser: function () {
            return new Promise(function (resolve) {
                var stop = firebase.auth().onAuthStateChanged(function (user) { stop(); resolve(user); });
            });
        },

        credential: function (id, user, force) {
            user.getIdToken(force).then(function (token) {
                PSFW.reply(id, { ok: true, uid: user.uid, token: token, anonymous: user.isAnonymous, name: user.displayName || '' });
            }).catch(function (e) { PSFW.fail(id, e); });
        }
    },

    PSFirebaseWeb_SetCallback: function (callback) {
        PSFW.callback = callback;
    },

    PSFirebaseWeb_Init: function (sdkVersionPtr, configPtr, id) {
        if (PSFW.app) { PSFW.reply(id, { ok: true, projectId: PSFW.app.options.projectId }); return; }
        var version = UTF8ToString(sdkVersionPtr);
        var config;
        try { config = JSON.parse(UTF8ToString(configPtr)); } catch (e) { PSFW.fail(id, { code: 'FIREBASE_WEB_CONFIG', message: 'Config is not JSON' }); return; }
        var base = 'https://www.gstatic.com/firebasejs/' + version + '/';
        var urls = [base + 'firebase-app-compat.js', base + 'firebase-auth-compat.js'];
        if (config.measurementId) urls.push(base + 'firebase-analytics-compat.js');
        PSFW.load(urls, function () {
            try {
                PSFW.app = firebase.initializeApp(config);
                if (config.measurementId) {
                    PSFW.analytics = firebase.analytics();
                    PSFW.analytics.setAnalyticsCollectionEnabled(PSFW.collection);
                }
                PSFW.reply(id, { ok: true, projectId: config.projectId || '', analytics: !!PSFW.analytics });
            } catch (e) { PSFW.fail(id, e); }
        }, function (e) { PSFW.fail(id, e); });
    },

    PSFirebaseWeb_SignIn: function (id) {
        if (!PSFW.app) { PSFW.fail(id, { code: 'FIREBASE_WEB_NOT_INITIALIZED', message: 'Not initialized' }); return; }
        PSFW.restoredUser().then(function (user) {
            if (user) { PSFW.credential(id, user, false); return; }
            firebase.auth().signInAnonymously().then(function (result) {
                PSFW.credential(id, result.user, false);
            }).catch(function (e) { PSFW.fail(id, e); });
        });
    },

    PSFirebaseWeb_GetToken: function (force, id) {
        if (!PSFW.app) { PSFW.fail(id, { code: 'FIREBASE_WEB_NOT_INITIALIZED', message: 'Not initialized' }); return; }
        PSFW.restoredUser().then(function (user) {
            if (!user) { PSFW.fail(id, { code: 'NO_USER', message: 'No user is signed in' }); return; }
            PSFW.credential(id, user, force !== 0);
        });
    },

    PSFirebaseWeb_SignOut: function (id) {
        if (!PSFW.app) { PSFW.reply(id, { ok: true }); return; }
        firebase.auth().signOut().then(function () { PSFW.reply(id, { ok: true }); }).catch(function (e) { PSFW.fail(id, e); });
    },

    // 결과를 돌려주지 않는다(SDK 가 모아 보낸다). 분석이 없으면 0.
    PSFirebaseWeb_LogEvent: function (namePtr, paramsPtr) {
        if (!PSFW.analytics) return 0;
        var params = {};
        try { params = JSON.parse(UTF8ToString(paramsPtr)); } catch (e) { }
        PSFW.analytics.logEvent(UTF8ToString(namePtr), params);
        return 1;
    },

    PSFirebaseWeb_SetUserId: function (idPtr) {
        if (PSFW.analytics) PSFW.analytics.setUserId(idPtr ? UTF8ToString(idPtr) : null);
    },

    PSFirebaseWeb_SetCollection: function (enabled) {
        PSFW.collection = enabled !== 0;
        if (PSFW.analytics) PSFW.analytics.setAnalyticsCollectionEnabled(PSFW.collection);
    }
};

autoAddDeps(PSFirebaseWeb, '$PSFW');
mergeInto(LibraryManager.library, PSFirebaseWeb);
