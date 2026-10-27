#!/usr/bin/env python3
"""Keep build caches/proxy configuration isolated from unrelated Android work."""
import os
from pathlib import Path
from urllib.parse import urlparse
from urllib.request import getproxies

directory = Path(os.environ.get('GRADLE_USER_HOME', str(Path.home() / '.cache/escapeway/gradle')))
directory.mkdir(parents=True, exist_ok=True)
values = ['org.gradle.daemon=true', 'org.gradle.workers.max=3', 'org.gradle.jvmargs=-Xmx2048m']
proxy = getproxies().get('https') or getproxies().get('http')
if proxy:
    address = urlparse(proxy)
    if address.hostname and address.port:
        for protocol in ['http', 'https']:
            values += [f'systemProp.{protocol}.proxyHost={address.hostname}', f'systemProp.{protocol}.proxyPort={address.port}']
        values.append('systemProp.http.nonProxyHosts=localhost|127.*')
(directory / 'gradle.properties').write_text('\n'.join(values) + '\n')
print('Configured isolated Gradle cache and current proxy.')
