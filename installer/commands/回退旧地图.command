#!/bin/bash
cd "$(dirname "$0")" || exit 1
/usr/bin/python3 -IB "组件/manage.py" rollback || exit 1
