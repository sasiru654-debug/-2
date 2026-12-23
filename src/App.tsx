import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, CheckCircle2, Download } from 'lucide-react';
import RepairReportTab from './components/RepairReportTab';
import SystemSpecTab from './components/SystemSpecTab';
import SettingsCustomizerTab from './components/SettingsCustomizerTab';
import FileExplorerTab, { type PackageEdition, type PackageFile } from './components/FileExplorerTab';
import VerificationChecklistTab from './components/VerificationChecklistTab';
import ManualViewerTab from './components/ManualViewerTab';

type ActiveTab = 'manual' | 'verify' | 'report' | 'spec' | 'settings' | 'files';

interface FilesApiResponse {
  edition?: PackageEdition;
  appVersion?: string;
  files: PackageFile[];
  defaultSettingsIni: string;
}

const NAV_TABS: Array<{ id: ActiveTab; label: string }> = [
  { id: 'manual', label: '説明書・ヘルプ' },
  { id: 'verify', label: '機能確認・メモ' },
  { id: 'report', label: '修復レポート' },
  { id: 'spec', label: '全体仕様・図解' },
  { id: 'settings', label: 'settings.ini設定' },
  { id: 'files', label: 'ファイル一覧' },
];

export default function App() {
  const [activeTab, setActiveTab] = useState<ActiveTab>('manual');
  const [edition, setEdition] = useState<PackageEdition>('vbnet');
  const [psFiles, setPsFiles] = useState<PackageFile[]>([]);
  const [vbnetFiles, setVbnetFiles] = useState<PackageFile[]>([]);
  const [gigafileFiles, setGigafileFiles] = useState<PackageFile[]>([]);
  const [legacyFiles, setLegacyFiles] = useState<PackageFile[]>([]);
  const [defaultSettingsIni, setDefaultSettingsIni] = useState('');
  const [settingsIni, setSettingsIni] = useState('');
  const [selectedPsPath, setSelectedPsPath] = useState('settings.ini');
  const [selectedVbnetPath, setSelectedVbnetPath] = useState('PhotoTools.sln');
  const [selectedGigafilePath, setSelectedGigafilePath] = useState('README.md');
  const [selectedLegacyPath, setSelectedLegacyPath] = useState('README.txt');
  const [isLoading, setIsLoading] = useState(true);
  const [isDownloading, setIsDownloading] = useState(false);
  const [vbnetVersion, setVbnetVersion] = useState('1.5.1.0');
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [noticeMessage, setNoticeMessage] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    const loadFiles = async () => {
      try {
        setIsLoading(true);
        setErrorMessage(null);
        const [psRes, vbRes, gigaRes, legacyRes] = await Promise.all([
          fetch('/api/files?edition=ps'),
          fetch('/api/files?edition=vbnet'),
          fetch('/api/files?edition=gigafile'),
          fetch('/api/files?edition=legacy'),
        ]);
        if (!psRes.ok) {
          throw new Error(`PowerShell版のファイル一覧を取得できませんでした (${psRes.status})`);
        }
        const psData = (await psRes.json()) as FilesApiResponse;
        const vbData: FilesApiResponse = vbRes.ok
          ? ((await vbRes.json()) as FilesApiResponse)
          : { files: [], defaultSettingsIni: '' };
        const gigaData: FilesApiResponse = gigaRes.ok
          ? ((await gigaRes.json()) as FilesApiResponse)
          : { files: [], defaultSettingsIni: '' };
        const legacyData: FilesApiResponse = legacyRes.ok
          ? ((await legacyRes.json()) as FilesApiResponse)
          : { files: [], defaultSettingsIni: '' };
        if (!active) return;

        setPsFiles(psData.files);
        setVbnetFiles(vbData.files);
        if (vbData.appVersion) setVbnetVersion(vbData.appVersion);
        setGigafileFiles(gigaData.files);
        setLegacyFiles(legacyData.files);
        setDefaultSettingsIni(psData.defaultSettingsIni);
        setSettingsIni(psData.defaultSettingsIni);
        if (psData.files.length > 0 && !psData.files.some((f) => f.path === 'settings.ini')) {
          setSelectedPsPath(psData.files[0].path);
        }
        if (vbData.files.length > 0 && !vbData.files.some((f) => f.path === 'PhotoTools.sln')) {
          setSelectedVbnetPath(vbData.files[0].path);
        }
        if (gigaData.files.length > 0 && !gigaData.files.some((f) => f.path === 'README.md')) {
          setSelectedGigafilePath(gigaData.files[0].path);
        }
        if (legacyData.files.length > 0 && !legacyData.files.some((f) => f.path === 'README.txt')) {
          setSelectedLegacyPath(legacyData.files[0].path);
        }
      } catch (err) {
        if (!active) return;
        setErrorMessage(err instanceof Error ? err.message : '初期化中にエラーが発生しました。');
      } finally {
        if (active) setIsLoading(false);
      }
    };
    loadFiles();
    return () => {
      active = false;
    };
  }, []);

  const handleSelectFileFromReport = useCallback(
    (filePath: string) => {
      const normalized = filePath.replace(/^phototools_net\//, '');
      if (
        filePath.startsWith('phototools_net/') ||
        filePath.endsWith('.vb') ||
        filePath.endsWith('.vbproj') ||
        filePath.endsWith('.sln')
      ) {
        setEdition('vbnet');
        setSelectedVbnetPath(normalized);
      } else {
        setEdition('ps');
        setSelectedPsPath(filePath);
      }
      setActiveTab('files');
    },
    []
  );

  const handleDownloadZip = useCallback(
    async (targetEdition?: PackageEdition) => {
      const ed = targetEdition ?? edition;
      try {
        setIsDownloading(true);
        setErrorMessage(null);
        setNoticeMessage(null);
        const res = await fetch('/api/download-zip', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            edition: ed,
            settingsIni: ed === 'ps' ? settingsIni : undefined,
          }),
        });
        if (!res.ok) {
          throw new Error(`ZIP生成に失敗しました (${res.status})`);
        }
        const buffer = await res.arrayBuffer();
        const bytes = new Uint8Array(buffer);
        if (bytes.length < 22 || bytes[0] !== 0x50 || bytes[1] !== 0x4b || bytes[2] !== 0x03 || bytes[3] !== 0x04) {
          throw new Error('サーバーから有効なZIPデータを受信できませんでした。ページを再読み込みして再度お試しください。');
        }
        const headerVer = res.headers.get('X-PhotoTools-Version')?.trim() || vbnetVersion;
        if (ed === 'vbnet' && headerVer) {
          setVbnetVersion(headerVer);
        }
        const blob = new Blob([buffer], { type: 'application/zip' });
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        const downloadName =
          ed === 'vbnet'
            ? `PhotoTools_Net_v${headerVer}.zip`
            : ed === 'gigafile'
              ? 'GigaFileUploader_CrossOS.zip'
              : ed === 'legacy'
                ? 'PhotoTools_LegacyMerger.zip'
                : 'PhotoTools.zip';
        link.href = url;
        link.download = downloadName;
        link.style.display = 'none';
        document.body.appendChild(link);
        link.click();
        window.setTimeout(() => {
          link.remove();
          URL.revokeObjectURL(url);
        }, 60000);
        setNoticeMessage(
          ed === 'vbnet'
            ? `${downloadName} のダウンロードを開始しました（標準版 v${headerVer} / D:\\PhotoTools 統合導入対応）。`
            : ed === 'gigafile'
              ? 'GigaFileUploader_CrossOS.zip のダウンロードを開始しました（Mac / Linux / Windows 単体配布版・実行権限付き）。'
              : ed === 'legacy'
                ? 'PhotoTools_LegacyMerger.zip のダウンロードを開始しました（旧リスト2段階変換・統合 PowerShell単独版）。'
                : 'PhotoTools.zip（旧PowerShell版アーカイブ）のダウンロードを開始しました。'
        );
        window.setTimeout(() => setNoticeMessage(null), 5000);
      } catch (err) {
        setErrorMessage(err instanceof Error ? err.message : 'ZIPダウンロード中にエラーが発生しました。');
      } finally {
        setIsDownloading(false);
      }
    },
    [edition, settingsIni, vbnetVersion]
  );

  const isSettingsCustomized = settingsIni.trim() !== defaultSettingsIni.trim();
  const activeFiles =
    edition === 'vbnet'
      ? vbnetFiles
      : edition === 'gigafile'
        ? gigafileFiles
        : edition === 'legacy'
          ? legacyFiles
          : psFiles;
  const activeSelectedPath =
    edition === 'vbnet'
      ? selectedVbnetPath
      : edition === 'gigafile'
        ? selectedGigafilePath
        : edition === 'legacy'
          ? selectedLegacyPath
          : selectedPsPath;
  const handleSelectActivePath =
    edition === 'vbnet'
      ? setSelectedVbnetPath
      : edition === 'gigafile'
        ? setSelectedGigafilePath
        : edition === 'legacy'
          ? setSelectedLegacyPath
          : setSelectedPsPath;

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900 flex flex-col">
      <header className="sticky top-0 z-30 bg-white border-b border-slate-200">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 h-14 flex items-center justify-between gap-4">
          <div className="text-sm font-bold text-slate-900 tracking-tight whitespace-nowrap shrink-0">
            PhotoTools 修復・配布スタジオ
          </div>

          <nav className="flex items-center gap-2 overflow-x-auto">
            {NAV_TABS.map((tab) => {
              const active = activeTab === tab.id;
              return (
                <button
                  key={tab.id}
                  type="button"
                  onClick={() => setActiveTab(tab.id)}
                  className={`px-3 py-1.5 text-xs font-medium whitespace-nowrap shrink-0 border-b-2 transition-colors ${
                    active
                      ? 'border-slate-900 text-slate-900 font-semibold'
                      : 'border-transparent text-slate-600 hover:text-slate-900 hover:border-slate-300'
                  }`}
                >
                  {tab.label}
                  {tab.id === 'settings' && isSettingsCustomized && (
                    <span className="ml-1.5 font-mono text-[10px] text-amber-700">*</span>
                  )}
                </button>
              );
            })}
          </nav>

          <div className="flex items-center gap-2 shrink-0">
            <div className="hidden sm:inline-flex border border-slate-200 bg-slate-100 p-0.5">
              <button
                type="button"
                onClick={() => setEdition('vbnet')}
                className={`px-2 py-1 text-[11px] font-medium transition-colors whitespace-nowrap ${
                  edition === 'vbnet' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                VB.NET版
              </button>
              <button
                type="button"
                onClick={() => setEdition('gigafile')}
                className={`px-2 py-1 text-[11px] font-medium transition-colors whitespace-nowrap ${
                  edition === 'gigafile' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                ギガ便単体
              </button>
              <button
                type="button"
                onClick={() => setEdition('legacy')}
                className={`px-2 py-1 text-[11px] font-medium transition-colors whitespace-nowrap ${
                  edition === 'legacy' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                旧リスト統合
              </button>
              <button
                type="button"
                onClick={() => setEdition('ps')}
                className={`px-2 py-1 text-[11px] font-medium transition-colors whitespace-nowrap ${
                  edition === 'ps' ? 'bg-white text-slate-900 shadow-xs' : 'text-slate-500 hover:text-slate-900'
                }`}
              >
                旧PS版
              </button>
            </div>
            <button
              type="button"
              onClick={() => handleDownloadZip(edition)}
              disabled={isDownloading || isLoading}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 text-xs font-semibold bg-slate-900 text-white hover:bg-slate-800 disabled:opacity-50 whitespace-nowrap shrink-0 transition-colors"
            >
              <Download className="w-3.5 h-3.5" />
              <span>
                {isDownloading
                  ? 'ZIP作成中...'
                  : edition === 'vbnet'
                    ? `VB.NET版 ZIP (v${vbnetVersion})`
                    : edition === 'gigafile'
                      ? 'ギガ便単体 ZIP'
                      : edition === 'legacy'
                        ? '旧リスト統合 ZIP'
                        : '旧PS版 ZIP'}
              </span>
            </button>
          </div>
        </div>
      </header>

      <main className="flex-1 max-w-7xl w-full mx-auto px-4 sm:px-6 py-6 space-y-4">
        {errorMessage && (
          <div className="bg-red-50 border border-red-200 px-4 py-3 flex items-center gap-2.5 text-xs text-red-800">
            <AlertCircle className="w-4 h-4 text-red-600 shrink-0" />
            <span>{errorMessage}</span>
          </div>
        )}

        {noticeMessage && (
          <div className="bg-emerald-50 border border-emerald-200 px-4 py-3 flex items-center gap-2.5 text-xs text-emerald-800">
            <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
            <span>{noticeMessage}</span>
          </div>
        )}

        {isLoading ? (
          <div className="bg-white border border-slate-200 p-6 space-y-3">
            <div className="h-5 w-48 bg-slate-200 animate-pulse" />
            <div className="h-4 w-full bg-slate-100 animate-pulse" />
            <div className="h-4 w-5/6 bg-slate-100 animate-pulse" />
            <div className="h-64 w-full bg-slate-50 border border-slate-200 animate-pulse" />
          </div>
        ) : (
          <>
            {activeTab === 'manual' && <ManualViewerTab />}
            {activeTab === 'verify' && (
              <VerificationChecklistTab onSelectFile={handleSelectFileFromReport} />
            )}
            {activeTab === 'report' && (
              <RepairReportTab
                totalFiles={psFiles.length + vbnetFiles.length}
                onSelectFile={handleSelectFileFromReport}
                onOpenSpec={() => setActiveTab('spec')}
              />
            )}
            {activeTab === 'spec' && <SystemSpecTab onSelectFile={handleSelectFileFromReport} />}
            {activeTab === 'settings' && (
              <SettingsCustomizerTab
                settingsIni={settingsIni}
                defaultSettingsIni={defaultSettingsIni}
                onChangeSettingsIni={setSettingsIni}
                onDownloadZip={() => handleDownloadZip('ps')}
                isDownloading={isDownloading}
              />
            )}
            {activeTab === 'files' && (
              <FileExplorerTab
                edition={edition}
                onChangeEdition={setEdition}
                psCount={psFiles.length}
                vbnetCount={vbnetFiles.length}
                gigafileCount={gigafileFiles.length}
                legacyCount={legacyFiles.length}
                files={activeFiles}
                selectedPath={activeSelectedPath}
                onSelectPath={handleSelectActivePath}
                onDownloadZip={handleDownloadZip}
                isDownloading={isDownloading}
              />
            )}
          </>
        )}
      </main>
    </div>
  );
}
