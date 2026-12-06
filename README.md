# PKHeX Mobile (안드로이드)

안드로이드 폰·태블릿에서 쓰는 **PKHeX** 포트예요. 세이브 편집, **ALM(Auto Legality Mod)** 자동 적법화, **LiveHeX** 실시간 박스 편집을 한 앱에 담았어요.

- 기반: [kwsch/PKHeX](https://github.com/kwsch/PKHeX) `PKHeX.Core` + [santacrab2/PKHeX-Plugins](https://github.com/santacrab2/PKHeX-Plugins) `AutoMod`·`Injection`
- 버전 기준: [Secludedly/PKHeX-ALM-Releases](https://github.com/Secludedly/PKHeX-ALM-Releases) 처럼 **미공개 최신 master** 코드로 빌드 가능 (Actions 수동 실행 시 `bleeding_edge`)
- UI: Avalonia 12 · **1.0 새 화면** — 폰(아래 도크 + 가운데 '손에 든 포켓몬') / 태블릿 가로(레일 | 공간 | 편집기 3단) / 태블릿 세로(위 공간, 아래 편집기) 자동 전환, 라이트·다크
- 한국어: PKHeX 내장 한국어 문자열 + 한국어 UI, SUIT 글꼴 (한글 11,172자)

## 1.0 화면 구성

**손에 든 포켓몬**이 중심이에요. 박스에서 칸을 누르면 그 포켓몬을 손에 들고(편집기로 불러오고), 고친 뒤 '저장'을 누르면 꺼내 온 칸에 그대로 돌아가요. 다른 칸에 두고 싶으면 '놓기'로 칸을 골라요.

| 공간 | 내용 |
| --- | --- |
| 박스 | 칸 누르기 = 손에 들기, 한 번 더 = 편집기. 고친 채 다른 칸을 누르면 저장할지 물어봄. **옮기기**(박스끼리도), 지우기(확인), 칸마다 **부적법 점**(배경에서 검사), 박스 목록으로 이동, 박스 도구(ALM 일괄 적법화·쇼다운 복사·LiveHeX 박스 읽기/보내기) |
| 편집기 | 타입 색 받침 + **적법성 도장**, 기본·능력치·기술·출신·기타·검사 6구역. 긴 목록(포켓몬·기술·아이템·장소…)은 **검색 시트**: 글자·초성(ㄹㅈㅁ)·번호로 찾기. 성별은 그 종이 가질 수 있는 것만 보여요 |
| 검사 | 판정 + 고칠 점 / 참고할 점 / 만남 정보를 줄 단위로, ALM 적법화, 전체 보고서 |
| 만들기 | 쇼다운 세트(한 마리는 손에, 여러 마리는 빈 칸에), 만남 DB, 이상한 소포 DB, 살아있는 도감 |
| 세이브 | 저장·다른 이름으로·열기·빈 세이브, pk 파일 열기/내보내기, 트레이너(이름·ID·성별·소지금·플레이 시간), **가방**, **도감** |
| 라이브 | sys-botbase/NTR 접속, 박스 넘기면 자동 읽기, **칸을 바꾸면 게임에도 바로 보내기**(PC판 LiveHeX 와 같음, 끌 수 있음), 한 칸/박스 직접 주고받기, 가방·도감 블록 |
| 설정 | 화면 모드(기기 설정·밝게·어둡게), 배경 사진·진하기, 버전 정보 |

- 안드로이드 뒤로 가기: 시트 → 놓기/옮기기 → 편집기 → 박스 순서로 닫아요.
- 상태 표시줄·내비게이션 바까지 바탕을 깔고(가장자리까지 그리기) 안전 영역만 비워요.

## 기능 (0.9 까지 그대로)

| 구분 | 내용 |
| --- | --- |
| 세이브 | 열기(SAF 문서 선택기), 원본에 덮어쓰기, 다른 이름으로 저장, 게임별 **빈 세이브 만들기** |
| 편집 | 세대에 없는 항목은 자동으로 숨김(1·2세대 성격/특성/볼/PID 등), 종류·닉네임·레벨·성격/민트·폼·폼 인수·물건·특성·볼·친밀도·언어·알·성별·PID/EC·이로치 |
| 능력치 | 종족값 바, 개체값/노력치, 실수치 자동 계산, 성격 보정 표시, 대단한 특훈, 테라스탈 타입, 잠재파워 |
| 기술 | 기술 4개 + 포인트업, 떠올리기 기술, 적법한 기술/떠올리기 추천 |
| 가방 | **1세대 ~ Z-A 전 세대** 주머니별 아이템 추가·개수·최대·빼기, 이름순, 얻을 수 있는 아이템만 '모두 넣기'(개수 지정), 얻을 수 없는 조합 표시 |
| 도감 | **1세대 ~ Z-A** 종별 봤다/잡았다, 검색·필터, 모두 잡았다·이로치까지·모두 봤다·지우기 |
| 이상한 소포 DB | PKHeX 내장 4세대~Z-A 이벤트, 세이브 게임에 맞게 거름, 모든 이벤트를 생성해 **적법성 검사** → 기본 "적법만" |
| 인카운터 DB | 포켓몬·기술(최대 2개)·게임·이로치·알·만남 종류로 검색, 결과마다 생성해 **적법성 검사** |
| 트레이너 | 어버이·TID/SID·성별, 원래 게임, 만난 장소/레벨/날짜, 세이브 트레이너로 맞추기 |
| 기타 | 마크, 현재 소유자·소유자 이름/친밀도, 어버이/소유자 추억, 적법한 리본 모두 달기/떼기 |
| ALM | 1마리 적법화, 쇼다운 세트 → 적법 포켓몬, 박스 일괄 적법화, 박스 쇼다운 복사, **살아있는 도감** |
| LiveHeX | 게임 **가방**·**도감** 직접 읽기/보내기(읽은 뒤에만 보내기), SaltyNX·Tesla·dmnt 충돌 감지 안내, 게임·버전 자동 감지 |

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
FLOWTEST=1 dotnet run --project tools/Preview   # 1.0 화면 흐름: 손에 들기·제자리 저장·바꿀 때 확인·놓기·박스 넘어 옮기기·2세대 성별·초성 검색
dotnet run --project tools/Preview -- shots      # 폴드2 접힘(320x860)·S8 Ultra 가로/세로 화면 PNG (SHOTS=fold_* 로 골라 찍기)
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
src/PKHeX.Mobile          공용 UI·뷰모델 (Avalonia) — Theme(토큰·아이콘), Controls(FlowGrid·SlotGrid·PickerField·Glyph), Views
src/PKHeX.Mobile.Android  안드로이드 앱
src/PKHeX.Mobile.Desktop  데스크톱 미리보기
tools/Preview             폰/태블릿 크기 화면을 PNG 로 렌더링하고 회귀 검사를 돌리는 개발 도구
```

## 라이선스
GPL-3.0 (PKHeX 와 동일). PKHeX-Plugins 는 MIT, SUIT 글꼴은 OFL-1.1 이에요.
이 앱은 비공식 팬 프로젝트이며 Nintendo / The Pokémon Company / Game Freak 와 관련이 없어요. 본인이 소유한 게임과 세이브에만 사용해 주세요.
