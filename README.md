# ictskscw

## 백업 정보

- **한 줄 설명**: 스마트 횡단보도 관련 서버 프로그램 모음이에요. 카메라 영상과 번호판 인식으로 정지선 위반을 단속하는 서버(`SCWSvr`)와 교통 신호제어기와 연계하는 서버(`SCWProxy`)가 중심이에요. SCW는 Smart CrossWalk의 줄임말로 보여요(추정).
- **소속과 시기**: ㈜서경산업 R&D 부서 재직 중(2020–2024) 개발. 커밋 기간 2021-07-09 ~ 2024-07-09.
- **내 기여**: 전체 커밋 94개 중 61개(작성자 이름 `최성훈`, `shark667`, `sunghun`, `shark667@ictsk.com`). 나머지는 같은 부서 동료들의 커밋이에요.
- **브랜치**(13개): `main`(기본)과 현장 배포 브랜치들 — 은평(2023-01), 정지선 단속 개선(2023-02), 양천(2023-03·2023-10), 양산(2023-06), 양천 플랫폼 추가 작업, 제주(2023-11, 신호 연계), 제주 보행신호 연장(2024-03), 제주 STP 연동(2024-03). 그리고 원본 PC에만 있던 커밋을 보존한 `local/feature/2023-11-14-제주배포_신호연계`가 있어요(아래 백업 메모 참고).
- 공개 전환(2026-12-06): 비밀번호·토큰 값은 ********로 가렸어요.

### 주요 구성

| 위치 | 하는 일 |
|---|---|
| `SCWSvr/` | 정지선 위반 단속 서버(창 제목 "정지선 위반 단속 서버 V1.0") — 카메라 영상(RTSP) 보기, 검지 영역 설정, 번호판 인식(`LPR/`의 외부 인식 엔진), 장비·사이트 관리 |
| `SCWProxy/` | 교통신호 연계 서버(창 제목 "교통신호 연계 서버 V1.0") — 신호제어기 연동, 보행 신호 연장, 장비 제어 |
| `IctSKSCWProxyStresstest/` | `SCWProxy` 부하 시험 프로그램(이름 기준, 추정) |
| `SetupSCWProxy/` | `SCWProxy` 설치 프로젝트(`.vdproj`) |
| `1.Doc/` | 신호 연장 프로토콜, 신호제어기 연동 모듈 도움말(2021-11-15), 제주 아라초 신호제어기 연동 프로토콜, 패스넷 음성신호보조장치 프로토콜, 신호검지기 사용설명서 |
| `IctSKSCW.sln`, `IctSKSCWProxy.sln`, `IctSKSCW_All.sln` | 솔루션 파일 |
| `packages/` | NuGet 패키지 |

커밋 기록에 나오는 기능: 신호 연장, 바닥 신호등 연계, 단속 후 음성 송출, 무단횡단 전광판 표출, 비상벨(Aurora) 연계, 이노뎁 횡단보도 연동, 신규 신호 연계장치 처리.

### 기술

- C# / WPF, .NET Framework 4.7.1(`SCWSvr`)·4.6.1(`SCWProxy`), Visual Studio 2017/2019 솔루션
- Telerik UI for WPF(R2 2019), MySql.Data, SSH.NET, WatsonWebserver, log4net, Newtonsoft.Json, MahApps.Metro.IconPacks
- 번호판 인식: `SCWSvr/LPR/`의 외부 엔진 DLL(`StRecThreeModule32` 등)

### 빌드 메모

- `IctSKSCW.sln`이 옆 저장소를 상대 경로로 참조해요: `..\ictskcommon`(IctSkCommon), `..\thirdpartylib`(EmergencyBellLib), `..\ictskvideolibs`(RTSP, libH26xDec). `ictskvideolibs`는 이번 백업에 들어 있지 않아요(원본 Drive의 같은 `Git` 폴더에 있어요).
- Telerik UI for WPF R2 2019(상용)가 `C:\Program Files (x86)\Progress\` 아래에 설치돼 있어야 해요(csproj의 HintPath 기준).

### 백업 메모

- 원본 위치: Google Drive `내 드라이브/main_archive/2026-11-05/원본파일/ictsk/Main/Git/ictskscw` (회사 Git 서버에서 받아 둔 작업 사본)
- 백업일: 2026-12-06 — 전체 커밋 94개를 그대로 옮겼어요. 원본 사본의 로컬 브랜치와 서버 추적 브랜치(`origin/*`)를 합쳐, 이름마다 더 앞선 쪽 커밋을 브랜치로 올렸어요. `feature/2023-11-14-제주배포_신호연계`는 양쪽이 갈라져 있어서 서버 쪽을 원래 이름으로, 원본 PC에만 있던 커밋(2024-07-09 "신호 받는 부분 수정")은 `local/feature/2023-11-14-제주배포_신호연계`로 따로 올렸어요.
- 이력에서 뺀 파일: `SCWSvr/LPR.zip`(약 129MB) — GitHub의 파일당 100MB 제한 때문에 모든 커밋에서 뺐어요. 원본에는 그대로 있어요. 같은 위치의 `SCWSvr/LPR/` 폴더 파일들은 그대로 있어요. 그래서 이 파일이 들어 있던 커밋부터는 커밋 ID가 원본과 달라요.
- 98.3MB `SCWSvr/LPR/st2000_2.tam`은 100MB 아래라 이력에 그대로 있어요.
- 공개 저장소예요(2026-12-06 공개). 원본 이력은 비공개 보관본에 따로 있어요.
