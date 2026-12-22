# -*- coding: utf-8 -*-
"""make_shots.py — снимки экрана программы для отчёта (рисунки 3-8)."""
import json
import os
import subprocess
import time
import urllib.request

from playwright.sync_api import sync_playwright

ROOT = os.path.dirname(os.path.abspath(__file__))
APP = os.path.dirname(ROOT)
DOTNET = r'C:\Program Files\dotnet\dotnet.exe'
API_PROJ = os.path.join(APP, 'api', 'Uchet.Api')
CLIENT_PROJ = os.path.join(APP, 'client', 'Uchet.Client')
DB = os.path.join(ROOT, 'uchet_shots.db')
OUT = os.path.join(APP, 'скриншоты')
os.makedirs(OUT, exist_ok=True)
CLIENT = 'http://localhost:5081'

for path in (DB, DB + '-wal', DB + '-shm'):
    if os.path.exists(path):
        os.remove(path)

subprocess.run([DOTNET, 'build', os.path.join(APP, 'Uchet.sln'), '-v', 'q'], check=True)
procs = [
    subprocess.Popen([DOTNET, 'run', '--no-build', '--project', API_PROJ],
                     env=dict(os.environ, ConnectionStrings__Default='Data Source=' + DB),
                     stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL),
    subprocess.Popen([DOTNET, 'run', '--no-build', '--project', CLIENT_PROJ],
                     env=dict(os.environ, ASPNETCORE_ENVIRONMENT='Development'),
                     stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL),
]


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


try:
    assert wait_up('http://localhost:5080/api/stats', 401) and wait_up(CLIENT + '/', 200)
    with sync_playwright() as p:
        b = p.chromium.launch()
        pg = b.new_context(viewport={'width': 1240, 'height': 800}, device_scale_factor=2).new_page()
        pg.on('dialog', lambda d: d.accept())
        pg.goto(CLIENT)
        pg.wait_for_selector('#login', timeout=60000)
        pg.fill('#login', 'operator')
        pg.fill('#password', 'Ufanet2026')
        pg.click('#login-btn')
        pg.wait_for_selector('#d-body', timeout=30000)

        def wait_text(sel, sub):
            pg.wait_for_function("() => (document.querySelector(%s)?.innerText || '').includes(%s)"
                                 % (json.dumps(sel), json.dumps(sub)), timeout=15000)

        def wait_count(sel, n):
            pg.wait_for_function("() => document.querySelectorAll(%s).length === %d"
                                 % (json.dumps(sel), n), timeout=15000)

        pg.click('[data-tab=stats]')
        pg.wait_for_selector('#demo')
        pg.click('#demo')
        wait_text('#s-tiles .tile:nth-child(1) b', '6')

        pg.click('[data-tab=devices]')
        pg.wait_for_selector('#d-body tr:nth-child(6)')
        pg.screenshot(path=os.path.join(OUT, 'ris3_devices.png'), full_page=True)

        pg.fill('#d-inv', 'ПР-001')
        pg.fill('#d-ip', '999.1.1.1')
        pg.click('#d-add')
        wait_text('#d-errors', 'Укажите модель')
        pg.screenshot(path=os.path.join(OUT, 'ris4_errors.png'), full_page=True)
        pg.reload()
        pg.wait_for_selector('#d-body tr:nth-child(6)', timeout=30000)

        pg.fill('#df-q', 'kyocera')
        wait_count('#d-body tr', 1)
        pg.screenshot(path=os.path.join(OUT, 'ris5_search.png'), full_page=True)
        pg.fill('#df-q', '')
        wait_count('#d-body tr', 6)

        pg.click('[data-tab=requests]')
        pg.wait_for_selector('#r-inv option[value="ПР-002"]', state='attached')
        pg.select_option('#r-inv', 'ПР-002')
        pg.select_option('#r-kind', 'Неисправность')
        pg.select_option('#r-priority', 'Высокий')
        pg.fill('#r-author', 'Ахметов')
        pg.fill('#r-text', 'Не подключается к сети после переустановки драйвера')
        pg.screenshot(path=os.path.join(OUT, 'ris6_request_form.png'), full_page=True)

        pg.fill('#r-author', '')
        pg.fill('#r-text', '')
        pg.screenshot(path=os.path.join(OUT, 'ris7_requests.png'), full_page=True)

        pg.click('[data-tab=stats]')
        pg.wait_for_selector('#s-tiles')
        wait_text('#s-tiles .tile:nth-child(5) b', '5')
        pg.screenshot(path=os.path.join(OUT, 'ris8_stats.png'), full_page=True)
        b.close()
finally:
    for proc in procs:
        subprocess.run(['taskkill', '/F', '/T', '/PID', str(proc.pid)],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
print('shots done')