"use client";

import { useEffect, useRef, useState } from "react";

// The Unity WebGL build lives in public/unity-build (made by Unity: Infinite Store > Build Web).
const BUILD_URL = "/unity-build/Build";
const BUILD_NAME = "unity-build";

type UnityInstance = {
  Quit: () => Promise<void>;
};

type UnityConfig = {
  dataUrl: string;
  frameworkUrl: string;
  codeUrl: string;
  streamingAssetsUrl: string;
  companyName: string;
  productName: string;
  productVersion: string;
};

declare global {
  interface Window {
    createUnityInstance?: (
      canvas: HTMLCanvasElement,
      config: UnityConfig,
      onProgress?: (progress: number) => void,
    ) => Promise<UnityInstance>;
  }
}

// Unity reports any failed pointer-lock request as a fatal error and shows an alert. Those requests fail
// routinely (re-locking right after Esc, embedded browsers), and the game already pauses when the mouse
// is free, so swallow them before Unity's own handler sees them. Registered in the capture phase, which runs
// before the ordinary listeners (Unity's, and the Next.js dev overlay's) that were added earlier.
function ignorePointerLockErrors(event: PromiseRejectionEvent) {
  const reason: unknown = event.reason;
  if (reason instanceof DOMException && /pointer ?lock/i.test(reason.message)) {
    event.preventDefault();
    event.stopImmediatePropagation();
  }
}

// The loader script is added to the page once and shared, so a remount (React Strict Mode in dev,
// or navigating away and back) never loads it twice.
let loaderPromise: Promise<void> | null = null;

function loadUnityLoader(): Promise<void> {
  // Adding the same listener twice is a no-op, so this is safe on every call.
  window.addEventListener("unhandledrejection", ignorePointerLockErrors, { capture: true });
  if (window.createUnityInstance) return Promise.resolve();
  loaderPromise ??= new Promise<void>((resolve, reject) => {
    const script = document.createElement("script");
    script.src = `${BUILD_URL}/${BUILD_NAME}.loader.js`;
    script.async = true;
    script.onload = () => resolve();
    script.onerror = () => {
      loaderPromise = null;
      reject(new Error("The game files could not be loaded."));
    };
    document.body.appendChild(script);
  });
  return loaderPromise;
}

export default function UnityGame() {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const instanceRef = useRef<UnityInstance | null>(null);
  const [progress, setProgress] = useState(0);
  const [ready, setReady] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    const canvas = canvasRef.current;
    if (!canvas) return;

    // Start on the next tick: React Strict Mode (dev) mounts, unmounts and remounts at once, and this way
    // the first mount is cancelled before it downloads and boots a second copy of the game.
    const start = setTimeout(() => {
      loadUnityLoader()
        .then(() =>
          window.createUnityInstance!(
            canvas,
            {
              dataUrl: `${BUILD_URL}/${BUILD_NAME}.data.unityweb`,
              frameworkUrl: `${BUILD_URL}/${BUILD_NAME}.framework.js.unityweb`,
              codeUrl: `${BUILD_URL}/${BUILD_NAME}.wasm.unityweb`,
              streamingAssetsUrl: "/unity-build/StreamingAssets",
              companyName: "Infinite Store",
              productName: "Infinite Store",
              productVersion: "0.1",
            },
            (p) => {
              if (!cancelled) setProgress(p);
            },
          ),
        )
        .then((instance) => {
          if (cancelled) {
            void instance.Quit();
            return;
          }
          instanceRef.current = instance;
          setReady(true);
        })
        .catch((e: unknown) => {
          if (!cancelled) setError(e instanceof Error ? e.message : String(e));
        });
    }, 0);

    return () => {
      cancelled = true;
      clearTimeout(start);
      const instance = instanceRef.current;
      instanceRef.current = null;
      if (instance) void instance.Quit();
    };
  }, []);

  return (
    <div className="relative h-full w-full">
      <canvas
        ref={canvasRef}
        id="unity-canvas"
        tabIndex={-1}
        className="block h-full w-full outline-none"
      />
      {!ready && (
        <div className="absolute inset-0 flex flex-col items-center justify-center gap-4 bg-black text-zinc-400">
          {error ? (
            <p className="max-w-sm text-center text-sm text-red-400">{error}</p>
          ) : (
            <>
              <p className="text-xs uppercase tracking-[0.3em]">
                Opening the store… {Math.round(progress * 100)}%
              </p>
              <div className="h-1 w-56 overflow-hidden rounded bg-white/10">
                <div
                  className="h-full bg-zinc-300 transition-[width] duration-200"
                  style={{ width: `${progress * 100}%` }}
                />
              </div>
            </>
          )}
        </div>
      )}
    </div>
  );
}
