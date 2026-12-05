"""Fetch selected Poly Haven CC0 materials for the Citadel relief pass."""
from fetch_environment_library import metad,obtain,ROOT
from pathlib import Path
import json
OUT=ROOT/'tools/unity_pipeline/third_party/citadel-surfaces'
ASSETS=('sandstone_cracks','rock_boulder_cracked','rock_pitted_mossy','rocky_trail_02')
MAPS={'Diffuse':'albedo','nor_gl':'normal','Rough':'roughness','AO':'occlusion'}
def main():
    rows=[]
    for name in ASSETS:
        info=metad('https://api.polyhaven.com/info/'+name)
        data=metad('https://api.polyhaven.com/files/'+name)
        fs=[obtain(data[key]['1k']['jpg'],OUT/name,Path(label+'.jpg')) for key,label in MAPS.items()]
        rows.append({'asset':name,'source':'https://polyhaven.com/a/'+name,'authors':info.get('authors',{}),
                     'license':'CC0-1.0','license_url':'https://polyhaven.com/license','files':fs})
        print('CITADEL SCAN PASS',name,flush=True)
    (OUT/'source-lock.json').write_text(json.dumps(rows,indent=2)+'\n')
if __name__=='__main__':main()
