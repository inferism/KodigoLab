(function () {
  const MONACO_BASE = 'https://cdn.jsdelivr.net/npm/monaco-editor@0.52.2/min/vs';
  const instances = new Map();
  let loaderPromise = null;

  function loadMonaco() {
    if (window.monaco && window.monaco.editor) {
      return Promise.resolve(true);
    }
    if (loaderPromise) {
      return loaderPromise;
    }

    loaderPromise = new Promise((resolve) => {
      const timeout = setTimeout(() => resolve(false), 8000);

      function finish(ok) {
        clearTimeout(timeout);
        resolve(ok);
      }

      const script = document.createElement('script');
      script.src = MONACO_BASE + '/loader.js';
      script.async = true;
      script.onload = function () {
        if (!window.require) {
          finish(false);
          return;
        }
        window.require.config({ paths: { vs: MONACO_BASE } });
        window.require(
          ['vs/editor/editor.main'],
          function () {
            try {
              window.monaco.editor.defineTheme('kodigo-graphite', {
                base: 'vs-dark',
                inherit: true,
                rules: [
                  { token: 'keyword', foreground: '7DD3FC', fontStyle: 'bold' },
                  { token: 'string', foreground: 'FBBF24' },
                  { token: 'comment', foreground: '6B7280' },
                  { token: 'number', foreground: '6EE7B7' }
                ],
                colors: {
                  'editor.background': '#181B21',
                  'editor.foreground': '#ECEFF4',
                  'editorLineNumber.foreground': '#525B6B',
                  'editorLineNumber.activeForeground': '#9AA5B4',
                  'editor.lineHighlightBackground': '#1E2229',
                  'editorCursor.foreground': '#D97706',
                  'editor.selectionBackground': '#0F2940'
                }
              });
              finish(true);
            } catch {
              finish(false);
            }
          },
          function () {
            finish(false);
          }
        );
      };
      script.onerror = function () {
        finish(false);
      };
      document.head.appendChild(script);
    });

    return loaderPromise;
  }

  window.kodigoMonaco = {
    async create(elementId, initialCode, dotNetRef) {
      const loaded = await loadMonaco();
      if (!loaded) return false;

      const container = document.getElementById(elementId);
      if (!container) return false;

      this.dispose(elementId);

      const editor = window.monaco.editor.create(container, {
        value: initialCode || '',
        language: 'vb',
        theme: 'kodigo-graphite',
        fontFamily: "'JetBrains Mono', ui-monospace, SFMono-Regular, Menlo, Consolas, monospace",
        fontSize: 13.5,
        lineHeight: 21,
        minimap: { enabled: false },
        scrollBeyondLastLine: false,
        automaticLayout: true,
        tabSize: 4,
        insertSpaces: true,
        renderLineHighlight: 'line',
        padding: { top: 12, bottom: 12 }
      });

      const state = { editor, ignoreChange: false };
      instances.set(elementId, state);

      editor.onDidChangeModelContent(() => {
        if (state.ignoreChange) return;
        dotNetRef.invokeMethodAsync('OnEditorChanged', editor.getValue());
      });

      editor.addCommand(window.monaco.KeyMod.CtrlCmd | window.monaco.KeyCode.Enter, () => {
        dotNetRef.invokeMethodAsync('OnRunShortcut');
      });

      editor.addCommand(
        window.monaco.KeyMod.CtrlCmd | window.monaco.KeyMod.Shift | window.monaco.KeyCode.Enter,
        () => {
          dotNetRef.invokeMethodAsync('OnCheckShortcut');
        }
      );

      return true;
    },

    setValue(elementId, code) {
      const state = instances.get(elementId);
      if (!state) return;
      const next = code || '';
      if (state.editor.getValue() === next) return;
      state.ignoreChange = true;
      state.editor.setValue(next);
      state.ignoreChange = false;
    },

    setMarkers(elementId, markers) {
      const state = instances.get(elementId);
      if (!state || !window.monaco) return;
      const model = state.editor.getModel();
      if (!model) return;

      const mapped = (markers || []).map((m) => ({
        startLineNumber: Math.max(1, m.line || 1),
        startColumn: Math.max(1, m.column || 1),
        endLineNumber: Math.max(1, m.line || 1),
        endColumn: Math.max(2, (m.column || 1) + 8),
        message: (m.id ? m.id + ': ' : '') + (m.message || ''),
        severity:
          m.severity === 'Error'
            ? window.monaco.MarkerSeverity.Error
            : window.monaco.MarkerSeverity.Warning
      }));
      window.monaco.editor.setModelMarkers(model, 'kodigolab-vb', mapped);
    },

    dispose(elementId) {
      const state = instances.get(elementId);
      if (!state) return;
      state.editor.dispose();
      instances.delete(elementId);
    }
  };

  window.kodigoResize = {
    init(splitId, vHandleId, hHandleId, leftPaneId) {
      const split = document.getElementById(splitId);
      const vHandle = document.getElementById(vHandleId);
      const hHandle = document.getElementById(hHandleId);
      const leftPane = document.getElementById(leftPaneId);

      if (split && vHandle && !vHandle.dataset.bound) {
        vHandle.dataset.bound = '1';
        vHandle.addEventListener('pointerdown', (e) => {
          e.preventDefault();
          vHandle.setPointerCapture(e.pointerId);
          vHandle.classList.add('dragging');
          const onMove = (ev) => {
            const rect = split.getBoundingClientRect();
            const pct = ((ev.clientX - rect.left) / rect.width) * 100;
            const clamped = Math.min(75, Math.max(30, pct));
            split.style.setProperty('--split-left', clamped.toFixed(2) + '%');
          };
          const onUp = () => {
            vHandle.classList.remove('dragging');
            vHandle.removeEventListener('pointermove', onMove);
            vHandle.removeEventListener('pointerup', onUp);
          };
          vHandle.addEventListener('pointermove', onMove);
          vHandle.addEventListener('pointerup', onUp);
        });
        vHandle.addEventListener('dblclick', () => split.style.removeProperty('--split-left'));
      }

      if (leftPane && hHandle && !hHandle.dataset.bound) {
        hHandle.dataset.bound = '1';
        hHandle.addEventListener('pointerdown', (e) => {
          e.preventDefault();
          hHandle.setPointerCapture(e.pointerId);
          hHandle.classList.add('dragging');
          const onMove = (ev) => {
            const rect = leftPane.getBoundingClientRect();
            const height = rect.bottom - ev.clientY;
            const clamped = Math.min(Math.max(110, height), Math.max(160, rect.height - 160));
            leftPane.style.setProperty('--drawer-height', Math.round(clamped) + 'px');
          };
          const onUp = () => {
            hHandle.classList.remove('dragging');
            hHandle.removeEventListener('pointermove', onMove);
            hHandle.removeEventListener('pointerup', onUp);
          };
          hHandle.addEventListener('pointermove', onMove);
          hHandle.addEventListener('pointerup', onUp);
        });
        hHandle.addEventListener('dblclick', () => leftPane.style.removeProperty('--drawer-height'));
      }
    }
  };
})();
