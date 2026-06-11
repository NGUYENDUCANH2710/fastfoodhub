import requests

BASE_URL = "http://localhost:5298/api"

def diagnose():
    # 1. Login to get Admin Token
    print("Logging in as admin...")
    login_url = f"{BASE_URL}/auth/login"
    login_res = requests.post(login_url, json={"username": "admin", "password": "123456"})
    print("Login Status:", login_res.status_code)
    if login_res.status_code != 200:
        print("Login failed:", login_res.text)
        return
    
    token = login_res.json()["token"]
    headers = {
        "Authorization": f"Bearer {token}",
        "Content-Type": "application/json"
    }

    # 2. Test Get Products (api/menu/products?pageSize=1000)
    print("\nTesting GET /api/menu/products?pageSize=1000...")
    prod_url = f"{BASE_URL}/menu/products?pageSize=1000"
    prod_res = requests.get(prod_url, headers=headers)
    print("Products Status:", prod_res.status_code)
    print("Products Response:", prod_res.text)

    # 3. Test Get Revenue (api/report/revenue)
    print("\nTesting GET /api/report/revenue...")
    rev_url = f"{BASE_URL}/report/revenue"
    rev_res = requests.get(rev_url, headers=headers)
    print("Revenue Status:", rev_res.status_code)
    print("Revenue Response:", rev_res.text)

if __name__ == "__main__":
    diagnose()
