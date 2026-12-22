import express from 'express';
import type { Request, Response } from 'express';
import fs from 'node:fs';
import path from 'node:path';
import iconv from 'iconv-lite';
import JSZip from 'jszip';

interface PackageFileEntry {
  path: string;
  name: string;
  category: string;
  encoding: string;
  bytes: number;
  lines: number;
  content: string;
}

type PackageEdition = 'ps' | 'vbnet' | 'gigafile' | 'legacy';

const PORT = 3000;
const ROOT_DIR = process.cwd();
const PACKAGE_DIR = path.resolve(ROOT_DIR, 'phototools');
const VBNET_DIR = path.resolve(ROOT_DIR, 'phototools_net');
const GIGAFILE_DIR = path.resolve(ROOT_DIR, 'gigafile_standalone');
const LEGACY_DIR = path.resolve(ROOT_DIR, 'legacy_merger_standalone');

function resolveEdition(raw: unknown): PackageEdition {
  if (raw === 'vbnet') return 'vbnet';
  if (raw === 'gigafile') return 'gigafile';
  if (raw === 'legacy') return 'legacy';
  return 'ps';
}

function getEditionDir(edition: PackageEdition): string {
  if (edition === 'vbnet') return VBNET_DIR;
  if (edition === 'gigafile') return GIGAFILE_DIR;
  if (edition === 'legacy') return LEGACY_DIR;
  return PACKAGE_DIR;
}

function getCategory(relPath: string, edition: PackageEdition): string {
  const parts = relPath.split('/');
  if (edition === 'legacy') {
    if (relPath.toLowerCase().endsWith('.bat')) return '起動ランチャー';
    if (relPath.toLowerCase().endsWith('.txt') || relPath.toLowerCase().endsWith('.md')) return 'ガイド';
    return 'PowerShell本体';
  }
  if (edition === 'gigafile') {
    if (parts.length === 1) {
      if (relPath.endsWith('.command') || relPath.endsWith('.sh') || relPath.endsWith('.bat')) {
        return '起動ランチャー';
      }
      return '本体・ガイド';
    }
    if (parts[0] === '.github') {
      return '自動ビルド (.github)';
    }
    return `${parts[0]}/`;
  }
  if (edition === 'vbnet') {
    if (parts.length === 1) {
      return 'ソリューション・ガイド';
    }
    if (parts[0] === 'src' && parts.length >= 2) {
      return `${parts[1]}/`;
    }
    if (parts[0] === 'tests' && parts.length >= 2) {
      return `${parts[1]}/`;
    }
    return `${parts[0]}/`;
  }
  if (parts.length === 1) {
    return relPath.toLowerCase().endsWith('.bat') ? 'バッチランチャー' : '設定ファイル';
  }
  return `${parts[0]}/`;
}

function getEncodingLabel(relPath: string, raw: Buffer): string {
  const ext = path.extname(relPath).toLowerCase();
  const hasCrlf = raw.includes(Buffer.from('\r\n'));
  const lineEnding = hasCrlf ? 'CRLF' : 'LF';
  if (ext === '.bat') {
    return `CP932 (Shift-JIS) + ${lineEnding}`;
  }
  const hasBom = raw.length >= 3 && raw[0] === 0xef && raw[1] === 0xbb && raw[2] === 0xbf;
  return `${hasBom ? 'UTF-8 (BOM付)' : 'UTF-8'} + ${lineEnding}`;
}

function decodeBuffer(relPath: string, raw: Buffer): string {
  const ext = path.extname(relPath).toLowerCase();
  if (ext === '.bat') {
    return iconv.decode(raw, 'cp932');
  }
  let text = raw.toString('utf8');
  if (text.charCodeAt(0) === 0xfeff) {
    text = text.slice(1);
  }
  return text;
}

function walkPackageFiles(dir: string, baseDir: string): string[] {
  const entries = fs.readdirSync(dir, { withFileTypes: true });
  const results: string[] = [];
  for (const entry of entries) {
    if (entry.name.startsWith('.') && entry.name !== '.github') continue;
    const lowerName = entry.name.toLowerCase();
    if (
      lowerName === 'gemini_api_key.dat' ||
      lowerName === 'scene_history.json' ||
      lowerName === 'x_history.json' ||
      lowerName === 'updater_settings.json' ||
      lowerName === 'updater_settings_net.json'
    ) {
      continue;
    }
    if (
      entry.isDirectory() &&
      (lowerName === 'bin' ||
        lowerName === 'obj' ||
        lowerName === '.vs' ||
        lowerName === '__pycache__' ||
        lowerName === 'publish' ||
        lowerName === 'backup')
    ) {
      continue;
    }
    const fullPath = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      results.push(...walkPackageFiles(fullPath, baseDir));
    } else if (entry.isFile()) {
      const rel = path.relative(baseDir, fullPath).replace(/\\/g, '/');
      results.push(rel);
    }
  }
  return results;
}

function sortRelPaths(paths: string[]): string[] {
  return [...paths].sort((a, b) => {
    const aDepth = a.includes('/') ? 1 : 0;
    const bDepth = b.includes('/') ? 1 : 0;
    if (aDepth !== bDepth) return aDepth - bDepth;
    return a.localeCompare(b, 'en');
  });
}

function encodeUtf8BomCrlf(text: string): Buffer {
  const normalized = text.replace(/^\uFEFF/, '').replace(/\r\n/g, '\n').replace(/\r/g, '\n').replace(/\n/g, '\r\n');
  const bom = Buffer.from([0xef, 0xbb, 0xbf]);
  return Buffer.concat([bom, Buffer.from(normalized, 'utf8')]);
}

function getVbNetVersion(): string {
  const appProjPath = path.join(VBNET_DIR, 'src', 'PhotoTools.App', 'PhotoTools.App.vbproj');
  if (fs.existsSync(appProjPath)) {
    const projText = fs.readFileSync(appProjPath, 'utf8');
    const vm = projText.match(/<Version>([^<]+)<\/Version>/i);
    if (vm && vm[1]) return vm[1].trim();
  }
  return '1.5.0.0';
}

async function startServer(): Promise<void> {
  const app = express();
  app.use(express.json({ limit: '2mb' }));

  app.get('/api/files', (req: Request, res: Response) => {
    try {
      const edition = resolveEdition(req.query.edition);
      const targetDir = getEditionDir(edition);
      if (!fs.existsSync(targetDir)) {
        res.status(404).json({ error: `${path.basename(targetDir)} ディレクトリが見つかりません。` });
        return;
      }
      const relPaths = sortRelPaths(walkPackageFiles(targetDir, targetDir));
      const files: PackageFileEntry[] = relPaths.map((relPath) => {
        const fullPath = path.join(targetDir, relPath);
        const raw = fs.readFileSync(fullPath);
        const content = decodeBuffer(relPath, raw);
        const lines = content.length === 0 ? 0 : content.split(/\r\n|\r|\n/).length;
        return {
          path: relPath,
          name: path.basename(relPath),
          category: getCategory(relPath, edition),
          encoding: getEncodingLabel(relPath, raw),
          bytes: raw.length,
          lines,
          content,
        };
      });

      const settingsEntry = edition === 'ps' ? files.find((f) => f.path === 'settings.ini') : undefined;
      res.json({
        edition,
        appVersion: edition === 'vbnet' ? getVbNetVersion() : undefined,
        files,
        defaultSettingsIni: settingsEntry ? settingsEntry.content : '',
      });
    } catch (err) {
      const message = err instanceof Error ? err.message : 'ファイル一覧の取得に失敗しました。';
      res.status(500).json({ error: message });
    }
  });

  app.get('/api/file', (req: Request, res: Response) => {
    try {
      const edition = resolveEdition(req.query.edition);
      const targetDir = getEditionDir(edition);
      const requested = typeof req.query.path === 'string' ? req.query.path : '';
      if (!requested) {
        res.status(400).json({ error: 'path パラメータが必要です。' });
        return;
      }
      const resolved = path.resolve(targetDir, requested);
      if (!resolved.startsWith(targetDir + path.sep) || !fs.existsSync(resolved) || !fs.statSync(resolved).isFile()) {
        res.status(404).json({ error: '指定されたファイルが見つかりません。' });
        return;
      }
      const raw = fs.readFileSync(resolved);
      const fileName = path.basename(resolved);
      res.setHeader('Content-Type', 'application/octet-stream');
      res.setHeader('Content-Disposition', `attachment; filename*=UTF-8''${encodeURIComponent(fileName)}`);
      res.send(raw);
    } catch (err) {
      const message = err instanceof Error ? err.message : 'ファイルのダウンロードに失敗しました。';
      res.status(500).json({ error: message });
    }
  });

  const handleDownloadZip = async (req: Request, res: Response) => {
    try {
      const edition = resolveEdition(req.body?.edition ?? req.query.edition);
      const targetDir = getEditionDir(edition);
      if (!fs.existsSync(targetDir)) {
        res.status(404).json({ error: `${path.basename(targetDir)} ディレクトリが見つかりません。` });
        return;
      }
      const customSettings =
        edition === 'ps' && typeof req.body?.settingsIni === 'string' ? req.body.settingsIni : null;
      const relPaths = sortRelPaths(walkPackageFiles(targetDir, targetDir));
      const zip = new JSZip();

      for (const relPath of relPaths) {
        if (edition === 'ps' && relPath === 'settings.ini' && customSettings !== null && customSettings.trim().length > 0) {
          zip.file(relPath, encodeUtf8BomCrlf(customSettings));
        } else {
          const fullPath = path.join(targetDir, relPath);
          const raw = fs.readFileSync(fullPath);
          if (edition === 'gigafile') {
            const isExec = relPath.endsWith('.command') || relPath.endsWith('.sh') || relPath.endsWith('.py');
            zip.file(relPath, raw, { unixPermissions: isExec ? '755' : '644' });
          } else {
            zip.file(relPath, raw);
          }
        }
      }

      const zipBuffer = await zip.generateAsync({
        type: 'nodebuffer',
        platform: edition === 'gigafile' ? 'UNIX' : 'DOS',
        compression: 'DEFLATE',
        compressionOptions: { level: 6 },
      });

      if (zipBuffer.length < 22 || zipBuffer[0] !== 0x50 || zipBuffer[1] !== 0x4b) {
        throw new Error('生成されたZIPデータの検証に失敗しました。');
      }

      const now = new Date();
      const pad = (n: number) => String(n).padStart(2, '0');
      const timestamp = `${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}_${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}`;
      const vbnetVer = getVbNetVersion();
      const zipPrefix =
        edition === 'vbnet'
          ? `PhotoTools_Net_v${vbnetVer}`
          : edition === 'gigafile'
            ? 'GigaFileUploader_CrossOS'
            : edition === 'legacy'
              ? 'PhotoTools_LegacyMerger'
              : 'PhotoTools';
      const zipFilename = `${zipPrefix}_${timestamp}.zip`;

      res.status(200);
      res.setHeader('Content-Type', 'application/zip');
      res.setHeader('Content-Disposition', `attachment; filename="${zipFilename}"`);
      res.setHeader('X-PhotoTools-Version', vbnetVer);
      res.setHeader('Access-Control-Expose-Headers', 'Content-Disposition, X-PhotoTools-Version');
      res.setHeader('Content-Length', String(zipBuffer.length));
      res.setHeader('Cache-Control', 'no-store, no-cache, must-revalidate, private');
      res.setHeader('Pragma', 'no-cache');
      res.setHeader('X-Content-Type-Options', 'nosniff');
      res.end(zipBuffer);
    } catch (err) {
      const message = err instanceof Error ? err.message : 'ZIP生成に失敗しました。';
      res.status(500).json({ error: message });
    }
  };

  app.post('/api/download-zip', handleDownloadZip);
  app.get('/api/download-zip', handleDownloadZip);

  app.get('/api/manual', (_req: Request, res: Response) => {
    try {
      const helpVbPath = path.join(VBNET_DIR, 'src', 'PhotoTools.Core', 'Services', 'HelpContentService.vb');
      if (!fs.existsSync(helpVbPath)) {
        res.status(404).json({ error: 'HelpContentService.vb が見つかりません。' });
        return;
      }

      const rawHelp = fs.readFileSync(helpVbPath, 'utf8').replace(/^\uFEFF/, '');
      const version = getVbNetVersion();

      const unescapeVb = (s: string) => s.replace(/""/g, '"');
      const extractVbStringExpr = (expr: string): string => {
        const parts: string[] = [];
        const rx = /"((?:""|[^"])*)"|Environment\.NewLine/g;
        let m: RegExpExecArray | null;
        while ((m = rx.exec(expr)) !== null) {
          if (m[0] === 'Environment.NewLine') {
            parts.push('\n');
          } else {
            parts.push(unescapeVb(m[1] ?? ''));
          }
        }
        return parts.join('');
      };

      const constMap = new Map<string, string>();
      const constRx = /Public\s+Const\s+(Topic\w+)\s+As\s+String\s*=\s*"((?:""|[^"])*)"/g;
      let cm: RegExpExecArray | null;
      while ((cm = constRx.exec(rawHelp)) !== null) {
        constMap.set(cm[1], unescapeVb(cm[2]));
      }

      const buildIdx = rawHelp.indexOf('Private Shared Function BuildTopics()');
      const buildBody = buildIdx >= 0 ? rawHelp.slice(buildIdx) : rawHelp;
      const blocks = buildBody.split(/Dim\s+t\d+\s+As\s+New\s+HelpTopic\(\)\s+With\s*\{/).slice(1);

      const topics = blocks.map((block) => {
        const headerEnd = block.indexOf('}');
        const headerText = headerEnd >= 0 ? block.slice(0, headerEnd) : block;
        const restText = headerEnd >= 0 ? block.slice(headerEnd + 1) : '';

        const idConstMatch = headerText.match(/\.Id\s*=\s*(Topic\w+)/);
        const idStrMatch = headerText.match(/\.Id\s*=\s*"((?:""|[^"])*)"/);
        const id = idConstMatch ? (constMap.get(idConstMatch[1]) ?? idConstMatch[1]) : (idStrMatch ? unescapeVb(idStrMatch[1]) : '');

        const readProp = (name: string): string => {
          const rx = new RegExp(`\\.${name}\\s*=\\s*"((?:""|[^"])*)"`);
          const m = headerText.match(rx);
          return m ? unescapeVb(m[1]) : '';
        };

        const readArray = (propName: string): string[] => {
          const rx = new RegExp(`\\.${propName}\\.AddRange\\(\\{([\\s\\S]*?)\\}\\)`);
          const m = restText.match(rx);
          if (!m) return [];
          const items: string[] = [];
          const strRx = /"((?:""|[^"])*)"/g;
          let sm: RegExpExecArray | null;
          while ((sm = strRx.exec(m[1])) !== null) {
            items.push(unescapeVb(sm[1]));
          }
          return items;
        };

        const detailedSections: Array<{ heading: string; body: string }> = [];
        const detailRx = /\.DetailedSections\.Add\(New\s+HelpDetailSection\(\)\s+With\s*\{([\s\S]*?)\}\)/g;
        let dm: RegExpExecArray | null;
        while ((dm = detailRx.exec(restText)) !== null) {
          const secContent = dm[1];
          const hMatch = secContent.match(/\.Heading\s*=\s*"((?:""|[^"])*)"/);
          const bIdx = secContent.indexOf('.Body');
          const bodyRaw = bIdx >= 0 ? secContent.slice(bIdx) : '';
          detailedSections.push({
            heading: hMatch ? unescapeVb(hMatch[1]) : '',
            body: extractVbStringExpr(bodyRaw),
          });
        }

        return {
          id,
          numberLabel: readProp('NumberLabel'),
          title: readProp('Title'),
          shortTitle: readProp('ShortTitle'),
          keywords: readProp('Keywords'),
          quickSummary: readProp('QuickSummary'),
          quickSteps: readArray('QuickSteps'),
          quickTips: readArray('QuickTips'),
          detailedSections,
        };
      });

      res.json({
        version,
        credits: {
          creator: 'さーしる',
          developer: 'Google AI Studio',
          contactHandle: '@sa__siru',
          contactUrl: 'https://x.com/sa__siru',
          updateRepo: 'sasiru654-debug/-2',
        },
        topics,
      });
    } catch (err) {
      const message = err instanceof Error ? err.message : '説明書の読み込みに失敗しました。';
      res.status(500).json({ error: message });
    }
  });

  if (process.env.NODE_ENV !== 'production') {
    const { createServer: createViteServer } = await import('vite');
    const vite = await createViteServer({
      server: { middlewareMode: true, allowedHosts: true },
      appType: 'spa',
    });
    app.use(vite.middlewares);
  } else {
    const distDir = path.resolve(ROOT_DIR, 'dist');
    app.use(express.static(distDir));
    app.get('*', (_req: Request, res: Response) => {
      res.sendFile(path.join(distDir, 'index.html'));
    });
  }

  app.listen(PORT, '0.0.0.0', () => {
    console.log(`PhotoTools Repair Studio running at http://0.0.0.0:${PORT}`);
  });
}

startServer();
