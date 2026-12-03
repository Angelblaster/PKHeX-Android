# PKHeX Mobile (안드로이드)

안드로이드 폰·태블릿에서 쓰는 **PKHeX** 포트예요. 세이브 편집, **ALM(Auto Legality Mod)** 자동 적법화, **LiveHeX** 실시간 박스 편집을 한 앱에 담았어요.

- 기반: [kwsch/PKHeX](https://github.com/kwsch/PKHeX) `PKHeX.Core` + [santacrab2/PKHeX-Plugins](https://github.com/santacrab2/PKHeX-Plugins) `AutoMod`·`Injection`
- 버전 기준: [Secludedly/PKHeX-ALM-Releases](https://github.com/Secludedly/PKHeX-ALM-Releases) 처럼 **미공개 최신 master** 코드로 빌드 가능 (Actions 수동 실행 시 `bleeding_edge`)
- UI: Avalonia 12 — 폰(하단 탭) / 태블릿·가로(박스 | 편집 2단) 자동 전환, 라이트·다크 모드
- 한국어: PKHeX 내장 한국어 문자열 + 한국어 UI, Pretendard 글꼴

## 기능 (0.8)

| 구분 | 내용 |
| --- | --- |
| 세이브 | 열기(SAF 문서 선택기), 원본에 덮어쓰기, 다른 이름으로 저장, 게임별 **빈 세이브 만들기** |
| 박스 | 박스 전환·파티 보기, 탭하면 편집기로, 길게 누르면 메뉴, 이 칸에 저장/삭제, **옮기기**(두 칸 맞바꾸기) |
| 편집 | 세대에 없는 항목은 자동으로 숨김(1·2세대 성격/특성/볼/PID 등), 종류·닉네임·레벨·성격/민트·폼·폼 인수·물건·특성·볼·친밀도·언어·알·성별·PID/EC·이로치 |
| 능력치 | 종족값 바, 개체값/노력치, 실수치 자동 계산, 성격 보정 색 표시, 테라스탈 타입, 잠재파워 |
| 기술 | 기술 4개 + 포인트업, 떠올리기 기술, 적법한 기술/떠올리기 추천 |
| 가방 | **1세대 ~ Z-A 전 세대** 주머니별 아이템 추가·개수·MAX·삭제, 이름순 정렬, 얻을 수 있는 아이템만 '모두 넣기', 얻을 수 없는 아이템/개수 경고 표시 |
| 도감 | **1세대 ~ Z-A** 종별 봤다/잡았다, 검색·필터, 모두 잡음(완성)·모두 봄·이로치 포함 완성·지우기 (그 게임 도감에 실리는 종만 표시) |
| 이상한 소포 DB | PKHeX 내장 4세대~Z-A 이벤트, 세이브 게임에 맞게 거름, 불러올 때 **모든 이벤트를 생성해 적법성 검사** → 기본 "적법만 보기", 검색·포켓몬·세대·이로치·알 필터, 편집기로/박스 빈칸에 넣기. HOME 이벤트는 HOME 추적 값을 넣어 실제와 같게 생성 |
| 인카운터 DB | 포켓몬·기술(최대 2개)·게임·이로치·알·만남 종류(야생/고정/교환/이벤트/알)로 그 세이브에서 얻을 수 있는 만남 검색, 결과마다 생성해 **적법성 검사** → 기본 "적법만 보기", 편집기로/박스 빈칸에 넣기. 1·2세대(VC) 만남은 영어판 트레이너로, HOME 경유는 추적 값·떠올리기 기술을 실제 이동 과정처럼 보정 |
| 트레이너 | 어버이·TID/SID·성별, 원래 게임, 만난 장소/레벨/날짜, 세이브 트레이너로 맞추기 |
| 기타 | 마크(●▲■♥★◆), 현재 소유자·소유자 이름/친밀도, 어버이/소유자 추억(추억·대상·강도·기분) |
| 적법성 | 실시간 적법/부적법 표시 + 한국어 상세 보고서, 적법한 리본 모두 달기/떼기 |
| ALM | 1마리 적법화, 쇼다운 세트 → 적법 포켓몬 생성(여러 마리는 박스 빈칸에), 박스 일괄 적법화, 박스 쇼다운 복사, **살아있는 도감**(폼·이로치 옵션) |
| 트레이너 | 세이브의 이름·TID/SID·성별·소지금 편집, 플레이 시간 표시 |
| LiveHeX | 게임 **가방**(Z-A·SV·LA·BDSP·SWSH·FRLG)·**도감**(Z-A·LA·SWSH·FRLG) 직접 읽기/보내기 (읽은 뒤에만 보내기 허용), SaltyNX·Tesla·dmnt 충돌 자동 감지 안내, sys-botbase(스위치)/NTR(3DS) 접속, 게임·버전 자동 감지(세이브 없으면 빈 세이브 자동 생성), 한 마리/박스 단위 읽기·쓰기, 박스 넘기면 자동 읽기 |
| 파일 | pk* 파일 열기/내보내기 |
| 화면 | 원본 꽃잎 배경(라이트/다크), 배경 끄기·내 사진·진하기 조절 (메뉴 → 배경 설정) |

## 빌드

### GitHub Actions (권장)
`Build APK` 워크플로가 push 때마다 APK 를 만들어 **Actions → 실행 결과 → Artifacts** 에 올려요.
- **수동 실행**(Run workflow)에서 `bleeding_edge` 를 켜면 PKHeX / PKHeX-Plugins 를 최신 master 로 올려서 빌드해요.
- 버전은 루트의 `VERSION` 파일(예: `0.3`) + Actions 실행 번호로 붙어요. (예: `PKHeX-Mobile-0.3.5.apk`)
- `v0.3.0` 같은 태그를 푸시하면 Releases 에 APK 가 첨부돼요.

#### (선택) 고정 서명 키
업데이트를 덮어 설치하려면 항상 같은 키로 서명해야 해요. 저장소 **Settings → Secrets and variables → Actions** 에 아래 3개를 넣으면 그 키를 써요. (없으면 매번 디버그 키라 재설치가 필요할 수 있어요)

```bash
keytool -genkeypair -v -keystore release.keystore -alias pkhex -keyalg RSA -keysize 2048 -validity 10000
base64 -w0 release.keystore   # → ANDROID_KEYSTORE_BASE64
```
- `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`(위 예시면 `pkhex`)

### 로컬 빌드
```bash
git clone --recursive https://github.com/Angelblaster/PKHeX-Android
dotnet workload install android
dotnet publish src/PKHeX.Mobile.Android -c Release -f net10.0-android
# 데스크톱으로 UI 확인: dotnet run --project src/PKHeX.Mobile.Desktop
```

## 적법성 검증 (업데이트마다)
`tools/Preview` 로 업스트림을 올릴 때마다 아래를 돌려서 확인해요.
```bash
DEXTEST=1 dotnet run --project tools/Preview   # 게임별 살아있는 도감 + Z-A 개별 세트 적법성
BAGTEST=1 dotnet run --project tools/Preview   # 전 세대 가방 편집 → 세이브 반영 왕복 검사
DEXEDIT=1 dotnet run -c Release --project tools/Preview   # 전 세대 도감 완성/지우기/종별 편집 검사
GIFTTEST=1 dotnet run -c Release --project tools/Preview  # 게임별 이상한 소포 전체 생성 → 적법성 / "적법만 보기" 일치 검사
ENCTEST=1 dotnet run -c Release --project tools/Preview   # 게임별 9종 만남 검색 → 생성 → 적법성 / 불일치 검사
```
- PKHeX 26.12.02 + PKHeX-Plugins 75443c6 기준: Z-A·SV·LA·BDSP·SWSH·USUM·XY·ORAS·B2W2·HGSS·E·C·GS·Y 살아있는 도감 **전부 적법**
- 인카운터: 12개 게임 51,188건 중 50,355건 적법(98.4%), "적법만 보기" 목록 실제 생성 **불일치 0**
- 이상한 소포: 15개 게임 19,069건 생성 중 18,899건 적법(99.1%), "적법만 보기" 목록은 실제 생성 시 **불일치 0**

## 업스트림 패치
원본 서브모듈은 건드리지 않고, 빌드할 때만 아래를 고친 사본을 컴파일해요.
- `PKHeX-Plugins/.../ModLogic.cs`: 쇼다운 텍스트를 `'\r'` 로 잘라 쓰는 부분이 윈도우 전용이라, 안드로이드에서 살아있는 도감이 전부 실패하던 문제 (`src/Lib/PKHeX.Core.AutoMod` 의 `PatchModLogic`)

## 구조
```
external/PKHeX            (submodule) PKHeX.Core 소스, 스프라이트
external/PKHeX-Plugins    (submodule) ALM / LiveHeX 소스
src/Lib/*                 위 소스를 NuGet 없이 PKHeX.Core 소스에 묶어 컴파일하는 래퍼
src/PKHeX.Mobile          공용 UI·뷰모델 (Avalonia)
src/PKHeX.Mobile.Android  안드로이드 앱
src/PKHeX.Mobile.Desktop  데스크톱 미리보기
tools/Preview             폰/태블릿 크기 화면을 PNG 로 렌더링하는 개발 도구
tools/art                 꽃잎 배경 생성 스크립트 (저작권 캐릭터 없는 원본 그래픽)
```

## 라이선스
GPL-3.0 (PKHeX 와 동일). PKHeX-Plugins 는 MIT, Pretendard 글꼴은 OFL-1.1 이에요.
이 앱은 비공식 팬 프로젝트이며 Nintendo / The Pokémon Company / Game Freak 와 관련이 없어요. 본인이 소유한 게임과 세이브에만 사용해 주세요.
