# 키보드 테스터

Windows에서 키 입력을 확인하는 작은 WinForms 프로그램입니다. Releases에서 KeyboardTester.exe를 내려받아 실행하세요. 배열을 선택하고 테스트 시작을 누르면 현재 누른 키와 이미 확인한 키가 서로 다른 녹색으로 표시됩니다. 다른 창으로 이동하면 테스트가 중지됩니다. 하드웨어 및 드라이버 단축키는 작동할 수 있습니다.

104키, 87키, 한국어 106키 및 89키 배열을 지원합니다.

## 빌드

64비트 Windows의 PowerShell에서 다음 명령을 실행하세요.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:KeyboardTester.exe KeyboardTester.cs
```
