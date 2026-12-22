// One-to-one audio/video call between the two students of a session.
// SignalR (CallHub) carries only the connection setup; audio and video go directly browser to browser.
(function () {
    const root = document.getElementById("callRoot");
    if (!root || typeof signalR === "undefined") return;

    const sessionId = parseInt(root.dataset.sessionId, 10);
    const statusEl = document.getElementById("callStatus");
    const localVideo = document.getElementById("localVideo");
    const remoteVideo = document.getElementById("remoteVideo");
    const btnMic = document.getElementById("btnMic");
    const btnCam = document.getElementById("btnCam");
    const btnEnd = document.getElementById("btnEnd");

    // Public STUN servers help two browsers find each other. Very strict networks may also need a TURN server.
    const rtcConfig = { iceServers: [{ urls: ["stun:stun.l.google.com:19302", "stun:stun1.l.google.com:19302"] }] };

    const hub = new signalR.HubConnectionBuilder().withUrl("/hubs/call").withAutomaticReconnect().build();
    let pc = null;
    let localStream = null;
    let pendingCandidates = [];
    let ended = false;

    function setStatus(text, show = true) {
        statusEl.textContent = text;
        statusEl.classList.toggle("d-none", !show);
        document.body.dataset.callState = text;
    }

    async function getMedia() {
        try {
            return await navigator.mediaDevices.getUserMedia({ audio: true, video: true });
        } catch (e) {
            try { // no camera or camera refused: continue with audio only
                const audioOnly = await navigator.mediaDevices.getUserMedia({ audio: true });
                btnCam.disabled = true;
                return audioOnly;
            } catch (e2) {
                return null;
            }
        }
    }

    function createPeer() {
        pc = new RTCPeerConnection(rtcConfig);
        localStream.getTracks().forEach(t => pc.addTrack(t, localStream));

        pc.ontrack = e => {
            if (remoteVideo.srcObject !== e.streams[0]) remoteVideo.srcObject = e.streams[0];
        };
        pc.onicecandidate = e => {
            if (e.candidate) hub.invoke("Signal", sessionId, "candidate", JSON.stringify(e.candidate));
        };
        pc.onconnectionstatechange = () => {
            if (pc.connectionState === "connected") setStatus("connected", false);
            else if (pc.connectionState === "failed") setStatus("Connection failed. Check your network and try again.");
            else if (pc.connectionState === "disconnected") setStatus("Reconnecting...");
        };
    }

    async function makeOffer() {
        closePeer();
        createPeer();
        const offer = await pc.createOffer();
        await pc.setLocalDescription(offer);
        await hub.invoke("Signal", sessionId, "offer", JSON.stringify(pc.localDescription));
    }

    async function onSignal(type, payload) {
        const data = JSON.parse(payload);
        if (type === "offer") {
            closePeer();
            createPeer();
            await pc.setRemoteDescription(data);
            await flushCandidates();
            const answer = await pc.createAnswer();
            await pc.setLocalDescription(answer);
            await hub.invoke("Signal", sessionId, "answer", JSON.stringify(pc.localDescription));
        } else if (type === "answer" && pc) {
            await pc.setRemoteDescription(data);
            await flushCandidates();
        } else if (type === "candidate") {
            if (pc && pc.remoteDescription) await pc.addIceCandidate(data).catch(() => { });
            else pendingCandidates.push(data); // arrived before the offer/answer
        }
    }

    async function flushCandidates() {
        for (const c of pendingCandidates) await pc.addIceCandidate(c).catch(() => { });
        pendingCandidates = [];
    }

    function closePeer() {
        if (pc) { pc.ontrack = pc.onicecandidate = pc.onconnectionstatechange = null; pc.close(); pc = null; }
        pendingCandidates = [];
        remoteVideo.srcObject = null;
    }

    async function endCall() {
        if (ended) return;
        ended = true;
        closePeer();
        if (localStream) localStream.getTracks().forEach(t => t.stop());
        try { await hub.invoke("Leave"); } catch { }
        try { await hub.stop(); } catch { }
        window.location.href = "/Sessions";
    }

    btnEnd.addEventListener("click", endCall);
    window.addEventListener("pagehide", () => { if (!ended) hub.stop(); });

    btnMic.addEventListener("click", () => {
        const track = localStream && localStream.getAudioTracks()[0];
        if (!track) return;
        track.enabled = !track.enabled;
        btnMic.classList.toggle("off", !track.enabled);
        btnMic.querySelector("i").className = "bi " + (track.enabled ? "bi-mic-fill" : "bi-mic-mute-fill");
    });

    btnCam.addEventListener("click", () => {
        const track = localStream && localStream.getVideoTracks()[0];
        if (!track) return;
        track.enabled = !track.enabled;
        btnCam.classList.toggle("off", !track.enabled);
        btnCam.querySelector("i").className = "bi " + (track.enabled ? "bi-camera-video-fill" : "bi-camera-video-off-fill");
    });

    hub.on("PeerJoined", () => { setStatus("Connecting..."); makeOffer(); });
    hub.on("Signal", (type, payload) => onSignal(type, payload));
    hub.on("PeerLeft", () => { closePeer(); setStatus("Your partner left the call. You can wait for them to rejoin."); });

    (async function start() {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            setStatus("This browser cannot make calls. Use a recent Chrome, Edge, Firefox or Safari over HTTPS.");
            return;
        }
        setStatus("Allow camera and microphone access...");
        localStream = await getMedia();
        if (!localStream) {
            setStatus("Camera and microphone are blocked. Allow them in the browser address bar and reload.");
            return;
        }
        localVideo.srcObject = localStream;

        await hub.start();
        const result = await hub.invoke("Join", sessionId);
        if (result === "ok") setStatus("Waiting for your partner to join...");
        else if (result === "full") setStatus("You are already in this call in another tab, or the room is full.");
        else if (result === "closed") setStatus("This call room is not open right now.");
        else setStatus("You cannot join this call.");
    })().catch(err => { console.error(err); setStatus("Could not start the call."); });
})();
