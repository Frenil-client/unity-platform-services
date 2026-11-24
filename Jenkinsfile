// Lobby Flow 빌드 파이프라인(SPEC 8).
// 에이전트: Unity 6000.3.9f1 과 라이선스가 있는 Windows PC(레이블 unity-windows). 설치와 설정은 docs/lobby-flow/guides/jenkins-setup.md.
// 배치 진입점은 패키지 com.frenil.addressables-delivery 의 CiBuild 다. 이 파일은 패키지 템플릿(Templates~/Jenkinsfile)에 v1/v2 콘텐츠 릴리스를 더한 것이다.
// main 폴링으로 시작된 실행은 무결성 검사와 EditMode, PlayMode 테스트만 한다. 빌드와 CCD 업로드는 사람이 파라미터를 골라 실행한다.
//   MODE=custom          : 플랫폼 하나에 대해 고른 단계(콘텐츠 출처, Addressables, 플레이어, 업로드)만 한다.
//   MODE=content-release : 고른 플랫폼마다 v1 전체 빌드 → 플레이어 → CCD v1 → v2 덮기 → 업데이트 빌드 → CCD v2 를 한 번에 하고,
//                          새 업데이트 기준 파일(addressables_content_state.bin)을 산출물로 남긴다. 커밋은 사람이 한다.
// 플랫폼 서비스 패키지(platform-services SPEC 11):
//   모든 실행이 카테고리 조합 컴파일(빈 프로젝트에 카테고리 하나씩 설치)을 한다.
//   vX.Y.Z 태그 빌드(멀티브랜치 작업의 태그 발견)는 테스트 씬 앱을 Windows, Android 로 만들고 GitHub 릴리스에 붙인다.
//   DEPLOY_WEBGL 은 테스트 앱을 WebGL 로 만들어 GitHub Pages 에 올린다(ci/pages.ps1).
//   끝나면 Discord 로 결과를 알린다(discord-webhook 이 없으면 건너뜀).
pipeline {
    agent { label 'unity-windows' }

    options {
        timestamps()
        disableConcurrentBuilds()
        buildDiscarder(logRotator(numToKeepStr: '20', artifactNumToKeepStr: '5'))
    }

    triggers {
        pollSCM('H/15 * * * *')
    }

    parameters {
        choice(name: 'MODE', choices: ['custom', 'content-release'], description: 'custom: 아래 단계를 골라 플랫폼 하나만. content-release: v1/v2 를 다시 빌드해 CCD 에 올리는 전체 절차(RELEASE_PLATFORMS 사용)')
        choice(name: 'RELEASE_PLATFORMS', choices: ['both', 'StandaloneWindows64', 'Android'], description: 'content-release 에서 처리할 플랫폼')
        choice(name: 'PLATFORM', choices: ['Android', 'StandaloneWindows64'], description: 'custom: Unity -buildTarget')
        choice(name: 'CONTENT', choices: ['main', 'content/v2'], description: 'custom: 원격 콘텐츠(Assets/LobbyFlowContent/Remote) 출처. content/v2 는 v2 패치를 만들 때 쓴다')
        choice(name: 'ADDRESSABLES', choices: ['update', 'full', 'none'], description: 'custom: update 는 커밋된 기준으로 콘텐츠 업데이트 빌드, full 은 기준을 새로 만든다')
        booleanParam(name: 'BUILD_PLAYER', defaultValue: true, description: 'custom: 개발 빌드(Windows 실행 파일 또는 APK)를 만들어 보관한다')
        choice(name: 'APP', choices: ['lobby-demo', 'platform-test', 'both'], description: 'custom: 만들 앱. lobby-demo 는 Boot → Lobby 데모 게임, platform-test 는 플랫폼 서비스 테스트 씬(패키지 이름 .platformtest, 함께 설치 가능)')
        booleanParam(name: 'DEPLOY_WEBGL', defaultValue: false, description: 'custom: 플랫폼 서비스 테스트 앱을 WebGL 로 만들어 GitHub Pages(gh-pages)에 올린다. PLATFORM 과 상관없이 WebGL 로 연다')
        booleanParam(name: 'UPLOAD_CCD', defaultValue: false, description: 'custom: CCD 에 올리고 릴리스를 만든다')
        choice(name: 'CCD_BADGE', choices: ['none', 'v1', 'v2'], description: 'custom: 새 릴리스에 붙일 콘텐츠 버전 배지(latest 는 CCD 가 옮긴다)')
    }

    environment {
        // 에이전트에 UNITY_EXE, UGS_EXE 환경 변수를 두면 그 경로를 쓴다.
        CI_LOGS = 'ci-logs'
    }

    stages {
        stage('무결성 검사') {
            steps {
                powershell 'ci/integrity.ps1'
            }
        }

        stage('EditMode 테스트') {
            steps {
                // -runTests 는 끝나면 스스로 종료한다(0 통과, 2 실패 있음).
                unity('editmode-tests', params.PLATFORM, "'-runTests','-testPlatform','EditMode','-testResults',\"\$PWD/ci-logs/editmode-results.xml\"")
            }
            post {
                always {
                    nunit testResultsPattern: 'ci-logs/editmode-results.xml', failIfNoResults: false
                }
            }
        }

        stage('PlayMode 테스트') {
            steps {
                // 미리보기 요청 규칙, 지연·실패 주입, 모의 패치를 실제 프레임 진행으로 검증한다(SPEC 8.4). 네트워크는 쓰지 않는다.
                unity('playmode-tests', params.PLATFORM, "'-runTests','-testPlatform','PlayMode','-testResults',\"\$PWD/ci-logs/playmode-results.xml\"")
            }
            post {
                always {
                    nunit testResultsPattern: 'ci-logs/playmode-results.xml', failIfNoResults: false
                }
            }
        }

        stage('카테고리 조합 컴파일') {
            steps {
                // 빈 프로젝트(ci-combos/<조합>)에 공통 + 카테고리 하나, 그리고 전체를 설치해 컴파일한다(SPEC 10.3 의 3번).
                powershell '''
                    ci/package-combos.ps1
                    exit $LASTEXITCODE
                '''
            }
        }

        stage('패키지 릴리스') {
            when { expression { isTagBuild() } }
            steps {
                // 태그와 패키지 버전, CHANGELOG 를 먼저 맞춰 본다. 틀리면 빌드하지 않는다.
                powershell """
                    ci/release.ps1 -Tag ${env.TAG_NAME} -CheckOnly
                    exit \$LASTEXITCODE
                """
                script {
                    for (target in ['StandaloneWindows64', 'Android']) {
                        // 플레이어 빌드 검사가 그 플랫폼의 Addressables 빌드를 요구한다. 커밋된 기준으로 업데이트 빌드만 하고 올리지 않는다.
                        def folder = platformFolder(target).toLowerCase()
                        unity("release-${folder}-addressables", target, addressablesArgs('update'))
                        unity("release-${folder}", target, playerArgs('platform-test'))
                        archivePlayer(target, 'platform-test')
                    }
                }
                withCredentials([string(credentialsId: 'github-release-token', variable: 'GITHUB_TOKEN')]) {
                    powershell """
                        ci/release.ps1 -Tag ${env.TAG_NAME} -Assets ${env.CI_LOGS}/PlatformTest-Windows.zip,Builds/Android/PlatformTest.apk
                        exit \$LASTEXITCODE
                    """
                }
            }
        }

        stage('원격 콘텐츠 선택') {
            when { expression { isCustomRun() && params.CONTENT == 'content/v2' } }
            steps {
                useRemoteContent('content/v2')
            }
        }

        stage('Addressables 빌드') {
            when { expression { isCustomRun() && params.ADDRESSABLES != 'none' } }
            steps {
                unity('addressables', params.PLATFORM, addressablesArgs(params.ADDRESSABLES))
            }
        }

        stage('플레이어 빌드') {
            when { expression { isCustomRun() && params.BUILD_PLAYER } }
            steps {
                script {
                    def apps = params.APP == 'both' ? ['lobby-demo', 'platform-test'] : [params.APP]
                    for (app in apps) {
                        unity("player-${app}", params.PLATFORM, playerArgs(app))
                        archivePlayer(params.PLATFORM, app)
                    }
                }
            }
        }

        stage('WebGL 배포') {
            when { expression { isCustomRun() && params.DEPLOY_WEBGL } }
            steps {
                script {
                    // Firebase 웹 설정은 저장소에 없다. 자격 증명이 있으면 빌드 전에 StreamingAssets 로 복사하고, 없으면 fake 와 local-log 로만 동작한다.
                    try {
                        withCredentials([file(credentialsId: 'firebase-web-config', variable: 'FIREBASE_WEB_CONFIG')]) {
                            powershell '''
                                New-Item -ItemType Directory -Force Assets/StreamingAssets | Out-Null
                                Copy-Item $env:FIREBASE_WEB_CONFIG Assets/StreamingAssets/firebase-web-config.json -Force
                            '''
                        }
                    } catch (err) {
                        echo "Firebase 웹 설정 없음: ${err.getMessage()}"
                    }
                }
                unity('webgl-player', 'WebGL', playerArgs('platform-test'))
                powershell "Compress-Archive -Path Builds/WebGL/PlatformTest/* -DestinationPath ${env.CI_LOGS}/PlatformTest-WebGL.zip -Force"
                archiveArtifacts artifacts: "${env.CI_LOGS}/PlatformTest-WebGL.zip", fingerprint: true
                withCredentials([string(credentialsId: 'github-release-token', variable: 'GITHUB_TOKEN')]) {
                    powershell '''
                        ci/pages.ps1 -Source Builds/WebGL/PlatformTest
                        exit $LASTEXITCODE
                    '''
                }
            }
            post {
                always {
                    powershell 'Remove-Item -Force -ErrorAction SilentlyContinue Assets/StreamingAssets/firebase-web-config.json'
                }
            }
        }

        stage('CCD 업로드') {
            when { expression { isCustomRun() && params.UPLOAD_CCD } }
            steps {
                withCcdKeys {
                    unity('ccd-upload', params.PLATFORM, uploadArgs(params.CCD_BADGE))
                }
            }
        }

        stage('콘텐츠 릴리스') {
            when { expression { isManualRun() && params.MODE == 'content-release' } }
            steps {
                script {
                    def targets = params.RELEASE_PLATFORMS == 'both' ? ['StandaloneWindows64', 'Android'] : [params.RELEASE_PLATFORMS]
                    for (target in targets) {
                        def folder = platformFolder(target)
                        def tag = folder.toLowerCase()

                        // v1: 기준을 새로 만들고, 그 기준으로 만든 플레이어가 출시본(v1 설치본) 역할을 한다.
                        stage("${folder} v1") {
                            useRemoteContent('main')
                            unity("${tag}-v1-addressables", target, addressablesArgs('full'))
                            unity("${tag}-player", target, playerArgs('lobby-demo'))
                            archivePlayer(target, 'lobby-demo')
                            powershell """
                                New-Item -ItemType Directory -Force ci-logs/baseline/${folder} | Out-Null
                                Copy-Item Assets/AddressableAssetsData/${folder}/addressables_content_state.bin ci-logs/baseline/${folder}/
                            """
                            withCcdKeys {
                                // 바로 뒤 v2 가 latest 를 옮기므로 여기서는 latest 를 읽지 않는다. 읽으면 CDN 이 그 응답을 캐시해 v2 의 latest 검증이 실패한다.
                                unity("${tag}-v1-upload", target, uploadArgs('v1', false))
                            }
                        }

                        // v2: 체크아웃 없이 같은 작업 폴더에서 방금 만든 기준으로 업데이트 빌드를 한다.
                        stage("${folder} v2") {
                            useRemoteContent('content/v2')
                            unity("${tag}-v2-addressables", target, addressablesArgs('update'))
                            withCcdKeys {
                                unity("${tag}-v2-upload", target, uploadArgs('v2'))
                            }
                            useRemoteContent('main')
                        }
                    }
                }
            }
        }
    }

    post {
        always {
            // content/v2 로 덮은 Remote/ 를 되돌려 다음 실행이 main 상태에서 시작하게 한다.
            useRemoteContent('main')
            archiveArtifacts artifacts: 'ci-logs/*.log, ci-logs/*.xml, ci-logs/baseline/**', allowEmptyArchive: true
            notify()
        }
    }
}

// 사람이 눌러 시작한 실행인지. main 폴링으로 시작된 실행과 태그 빌드는 아래 사람용 단계를 하지 않는다.
def isManualRun() {
    return !isTagBuild() && currentBuild.getBuildCauses('hudson.triggers.SCMTrigger$SCMTriggerCause').isEmpty()
}

// 멀티브랜치 작업이 vX.Y.Z 태그를 빌드하는 중인지.
def isTagBuild() {
    return env.TAG_NAME != null && env.TAG_NAME ==~ /v\d+\.\d+\.\d+/
}

// 결과를 Discord 로 알린다. 자격 증명이 없거나 보내기에 실패해도 빌드 결과는 그대로 둔다.
def notify() {
    def title = "${env.JOB_NAME} #${env.BUILD_NUMBER}" + (isTagBuild() ? " ${env.TAG_NAME}" : '')
    def result = currentBuild.currentResult
    try {
        withCredentials([string(credentialsId: 'discord-webhook', variable: 'DISCORD_WEBHOOK_URL')]) {
            powershell "ci/notify.ps1 -Result ${result} -Title '${title}' -Url '${env.BUILD_URL}'"
        }
    } catch (err) {
        echo "알림 건너뜀: ${err.getMessage()}"
    }
}

def isCustomRun() {
    return isManualRun() && params.MODE == 'custom'
}

// Unity 를 배치 모드로 한 번 실행한다. 로그는 ci-logs/<name>.log.
def unity(String name, String target, String arguments) {
    powershell """
        ci/unity.ps1 -Name ${name} -BuildTarget ${target} -Arguments ${arguments}
        exit \$LASTEXITCODE
    """
}

def addressablesArgs(String mode) {
    return "'-executeMethod','AddressablesDelivery.Editor.CiBuild.Addressables','-deliveryProfile','CCD','-deliveryMode','${mode}'"
}

// 앱을 골라 만든다(lobby-demo, platform-test). 빌드 씬 목록과 이름은 빌드 동안만 바꾼다(Assets/AppBuild/Editor/AppBuild.cs).
def playerArgs(String app) {
    return "'-executeMethod','ProjectBuild.Editor.AppBuild.Player','-app','${app}'"
}

// 업로드 뒤 공개 주소의 카탈로그 해시가 올린 것과 같은지까지 확인한다(원격 검증). checkLatest 가 false 면 붙인 배지만 본다.
def uploadArgs(String badge, boolean checkLatest = true) {
    return "'-executeMethod','AddressablesDelivery.Editor.CiBuild.Upload','-deliveryBadge','${badge}','-deliveryNotes','Jenkins #${env.BUILD_NUMBER} ${badge}','-deliveryCheckLatest','${checkLatest}'"
}

// 원격 콘텐츠 폴더만 main(v1) 또는 content/v2 로 맞춘다. 브랜치는 바꾸지 않는다(SPEC 5.7).
def useRemoteContent(String source) {
    if (source == 'content/v2') {
        powershell '''
            git fetch --no-tags origin '+refs/heads/content/v2:refs/remotes/origin/content/v2'
            git restore --source=origin/content/v2 -- Assets/LobbyFlowContent/Remote
            exit $LASTEXITCODE
        '''
    } else {
        powershell '''
            git restore -- Assets/LobbyFlowContent/Remote
            git clean -fdq -- Assets/LobbyFlowContent/Remote
            exit $LASTEXITCODE
        '''
    }
}

def withCcdKeys(Closure body) {
    withCredentials([
        string(credentialsId: 'ugs-service-key-id', variable: 'UGS_CLI_SERVICE_KEY_ID'),
        string(credentialsId: 'ugs-service-secret-key', variable: 'UGS_CLI_SERVICE_SECRET_KEY'),
    ]) {
        body()
    }
}

def archivePlayer(String target, String app) {
    def name = appFileName(app)
    if (target == 'Android') {
        archiveArtifacts artifacts: "Builds/Android/${name}.apk", fingerprint: true
    } else {
        powershell "Compress-Archive -Path Builds/Windows/${name}/* -DestinationPath ${env.CI_LOGS}/${name}-Windows.zip -Force"
        archiveArtifacts artifacts: "${env.CI_LOGS}/${name}-Windows.zip", fingerprint: true
    }
}

// AppBuild 가 쓰는 파일 이름.
def appFileName(String app) {
    return app == 'platform-test' ? 'PlatformTest' : 'LobbyDemo'
}

// Addressables 가 업데이트 기준 파일을 두는 플랫폼 폴더 이름(Assets/AddressableAssetsData/<폴더>).
def platformFolder(String target) {
    return target == 'Android' ? 'Android' : 'Windows'
}
