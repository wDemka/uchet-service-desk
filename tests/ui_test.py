"""ui_test.py — автоматические тесты интерфейса (13 проверок) в браузере Chromium.

Сам поднимает сервер API и клиент Blazor, гоняет тесты и останавливает процессы.
Запуск:  python ui_test.py   (нужны .NET SDK 10, pip install playwright,
python -m playwright install chromium)
"""
import json
import os
import subprocess
import sys
import time
import urllib.request

from playwright.sync_api import sync_playwright

ROOT = os.path.dirname(os.path.abspath(__file__))
APP = os.path.dirname(ROOT)
DOTNET = r'C:\Program Files\dotnet\dotnet.exe'
API_PROJ = os.path.join(APP, 'api', 'Uchet.Api')
CLIENT_PROJ = os.path.join(APP, 'client', 'Uchet.Client')
DB = os.path.join(ROOT, 'uchet_ui_test.db')
API = 'http://localhost:5080'
CLIENT = 'http://localhost:5081'

results = []


def check(name, condition):
    results.append((name, bool(condition)))
    print(('OK     ' if condition else 'ОШИБКА ') + name)


def wait_up(url, code, seconds=120):
    end = time.time() + seconds
    while time.time() < end:
        try:
            urllib.request.urlopen(url, timeout=2)
            return True
        except urllib.error.HTTPError as e:
            if e.code == code:
                return True
        except Exception:
            pass
        time.sleep(1)
    return False


procs = []
for path in (DB, DB + '-wal', DB + '-shm'):
    if os.path.exists(path):
        os.remove(path)

subprocess.run([DOTNET, 'build', os.path.join(APP, 'Uchet.sln'), '-v', 'q'], check=True)
env_api = dict(os.environ, ConnectionStrings__Default='Data Source=' + DB)
env_client = dict(os.environ, ASPNETCORE_URLS=CLIENT, ASPNETCORE_ENVIRONMENT='Development')
procs.append(subprocess.Popen([DOTNET, 'run', '--no-build', '--project', API_PROJ], env=env_api,
                              stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))
procs.append(subprocess.Popen([DOTNET, 'run', '--no-build', '--project', CLIENT_PROJ], env=env_client,
                              stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))

try:
    if not wait_up(API + '/api/stats', 401) or not wait_up(CLIENT + '/', 200):
        print('Серверы не поднялись')
        sys.exit(1)

    with sync_playwright() as p:
        browser = p.chromium.launch()
        page = browser.new_context(viewport={'width': 1200, 'height': 760}).new_page()
        js_errors = []
        page.on('pageerror', lambda e: js_errors.append(str(e)))
        page.on('dialog', lambda d: d.accept())
        page.goto(CLIENT)
        page.wait_for_selector('#login', timeout=60000)
        page.fill('#login', 'operator')
        page.fill('#password', 'Ufanet2026')
        page.click('#login-btn')
        page.wait_for_selector('#d-body', timeout=30000)

        def wait_text(sel, sub):
            page.wait_for_function(
                "() => (document.querySelector(%s)?.innerText || '').includes(%s)"
                % (json.dumps(sel), json.dumps(sub)), timeout=15000)

        def wait_count(sel, n):
            page.wait_for_function(
                "() => document.querySelectorAll(%s).length === %d" % (json.dumps(sel), n),
                timeout=15000)

        check('И1  программа открывается без ошибок JavaScript, список устройств пуст',
              not js_errors and 'Устройств нет' in page.inner_text('#d-body'))

        page.click('[data-tab=stats]')
        page.wait_for_selector('#demo')
        page.click('#demo')
        wait_text('#s-tiles .tile:nth-child(1) b', '6')
        wait_text('#s-tiles .tile:nth-child(5) b', '5')
        tiles = page.locator('#s-tiles .tile b')
        check('И2  демонстрационные данные: 6 устройств и 5 заявок',
              tiles.nth(0).inner_text() == '6' and tiles.nth(4).inner_text() == '5')

        page.click('[data-tab=devices]')
        page.wait_for_selector('#d-inv')
        page.fill('#d-inv', 'ПР-001')
        page.fill('#d-ip', '999.1.1.1')
        page.click('#d-add')
        wait_text('#d-errors', 'Укажите модель')
        err = page.inner_text('#d-errors')
        check('И3  неверные данные: показаны сообщения об ошибках',
              'уже есть в базе' in err and 'IP-адрес указан неверно' in err and 'Укажите модель' in err)

        n0 = page.locator('#d-body tr').count()
        page.fill('#d-inv', 'ПР-003')
        page.select_option('#d-type', 'МФУ')
        page.fill('#d-model', 'Brother DCP-L2540DNR')
        page.fill('#d-place', 'Каб. 4')
        page.fill('#d-ip', '192.168.10.23')
        page.click('#d-add')
        wait_count('#d-body tr', n0 + 1)
        check('И4  корректное устройство добавлено в таблицу',
              page.locator('#d-body tr').count() == n0 + 1 and page.inner_text('#d-errors') == '')

        page.fill('#df-q', 'kyocera')
        wait_count('#d-body tr', 1)
        check('И5  поиск «kyocera» оставляет одну строку (МФУ-001)',
              page.locator('#d-body tr').count() == 1 and 'МФУ-001' in page.inner_text('#d-body'))

        page.fill('#df-q', '')
        wait_count('#d-body tr', n0 + 1)
        page.select_option('#df-status', 'В ремонте')
        wait_count('#d-body tr', 1)
        wait_text('#d-body', 'МФУ-002')
        check('И6  фильтр «В ремонте» показывает только МФУ-002',
              page.locator('#d-body tr').count() == 1 and 'МФУ-002' in page.inner_text('#d-body'))
        page.select_option('#df-status', '')
        wait_count('#d-body tr', n0 + 1)

        page.click('[data-tab=requests]')
        page.wait_for_selector('#r-inv option[value="ПР-003"]', state='attached')
        page.select_option('#r-inv', 'ПР-003')
        page.select_option('#r-kind', 'Неисправность')
        page.select_option('#r-priority', 'Высокий')
        page.fill('#r-author', 'Ахметов')
        page.fill('#r-text', 'Не подключается к сети')
        page.click('#r-add')
        wait_text('#r-body tr:first-child', 'З-0006')
        first = page.inner_text('#r-body tr:first-child')
        check('И7  новая заявка: номер З-0006, статус «Новая»', 'З-0006' in first and 'Новая' in first)

        page.click('[data-adv="З-0006"]')
        page.click('[data-tab=devices]')
        page.wait_for_selector('#d-body')
        wait_text('#d-body', 'В ремонте')
        row = [r for r in page.locator('#d-body tr').all_inner_texts() if 'ПР-003' in r][0]
        check('И8  «Взять в работу» переводит устройство в «В ремонте»', 'В ремонте' in row)

        page.click('[data-tab=requests]')
        page.wait_for_selector('[data-adv="З-0006"]')
        page.click('[data-adv="З-0006"]')
        page.click('[data-tab=devices]')
        page.wait_for_selector('#d-body')
        wait_text('#d-body', '2026')
        row = [r for r in page.locator('#d-body tr').all_inner_texts() if 'ПР-003' in r][0]
        check('И9  «Закрыть» возвращает устройство в «В работе» и ставит дату ТО',
              'В работе' in row and '2026' in row)

        page.click('[data-tab=requests]')
        page.wait_for_selector('#r-text')
        page.fill('#r-text', 'abc')
        page.click('#r-add')
        wait_text('#r-errors', 'не менее 5 символов')
        check('И10 короткое описание заявки отклоняется', 'не менее 5 символов' in page.inner_text('#r-errors'))

        page.reload()
        page.wait_for_selector('#r-body', timeout=30000)
        page.click('[data-tab=devices]')
        page.wait_for_selector('#d-body', timeout=30000)
        wait_count('#d-body tr', n0 + 1)
        check('И11 данные сохраняются после перезагрузки страницы',
              page.locator('#d-body tr').count() == n0 + 1)

        page.click('[data-tab=requests]')
        page.wait_for_selector('#r-csv')
        with page.expect_download() as dl:
            page.click('#r-csv')
        data = open(dl.value.path(), encoding='utf-8-sig').read()
        check('И12 экспорт заявок в CSV: заголовок и 6 строк данных',
              data.startswith('№;Дата') and len(data.strip().splitlines()) == 7)

        page.click('[data-tab=stats]')
        page.wait_for_selector('#reset')
        page.click('#reset')
        wait_text('#s-tiles .tile:nth-child(1) b', '0')
        check('И13 очистка данных удаляет все устройства и заявки',
              page.locator('#s-tiles .tile b').nth(0).inner_text() == '0'
              and page.locator('#s-tiles .tile b').nth(4).inner_text() == '0')

        browser.close()
finally:
    for proc in procs:
        subprocess.run(['taskkill', '/F', '/T', '/PID', str(proc.pid)],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

bad = [n for n, ok in results if not ok]
print('\nИтого: пройдено %d, не пройдено %d' % (len(results) - len(bad), len(bad)))
sys.exit(1 if bad else 0)